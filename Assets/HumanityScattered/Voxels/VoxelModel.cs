using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace HumanityScattered.Voxels
{
    /// <summary>Finished model: chunk meshes (submesh 0 opaque, submesh 1 glass) plus, optionally, its voxel grid.</summary>
    public sealed class VoxelModel : IDisposable
    {
        public string name;
        public float cell;
        public readonly List<Mesh> chunks = new List<Mesh>();
        public Bounds bounds;
        public int triangles, vertices;
        public VoxelGrid grid;       // kept only when requested
        public LightVolume volume;   // kept only when requested

        public void Dispose()
        {
            grid?.Dispose(); volume?.Dispose();
            foreach (var m in chunks) if (m) UnityEngine.Object.Destroy(m);
            chunks.Clear();
        }
    }

    public struct BuildSettings
    {
        public float cell; public int chunk; public bool keepGrid; public bool lightVolume, keepReadable; public float aoRadius;
        public VoxelModel litBy; public float4x4 toLitBy; // bake lighting against another model's grid
        public static BuildSettings Default(float cell) => new BuildSettings { cell = cell, chunk = 64, aoRadius = math.max(0.5f, cell * 10), toLitBy = float4x4.identity };
    }

    /// <summary>
    /// Asynchronous recipe-to-mesh build: fill, mesh, light, upload. Each stage is a set of Burst jobs, so the caller can
    /// keep rendering a loading screen. A single changed chunk could be rebuilt the same way later (localised damage).
    /// </summary>
    public sealed unsafe class VoxelBuild : IDisposable
    {
        public static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm8, 4),
        };

        readonly VoxelRecipe recipe; readonly BuildSettings settings;
        NativeArray<VoxelOp> ops; NativeArray<VoxelLight> lights; NativeArray<float3> noAmbient;
        VoxelGrid grid; LightVolume volume;
        ChunkOutput* outputs; int chunkCount;
        JobHandle handle; int stage;
        public VoxelModel Result { get; private set; }

        public VoxelBuild(VoxelRecipe recipe, BuildSettings s)
        {
            this.recipe = recipe; settings = s;
            recipe.ComputeBounds(out var lo, out var hi);
            ops = new NativeArray<VoxelOp>(recipe.ops.ToArray(), Allocator.Persistent);
            lights = new NativeArray<VoxelLight>(recipe.lights.ToArray(), Allocator.Persistent);
            noAmbient = new NativeArray<float3>(1, Allocator.Persistent);
            grid = new VoxelGrid(s.cell, lo, hi);
            handle = grid.ScheduleFill(ops);
            if (s.lightVolume) { volume = new LightVolume(grid, 0.2f); handle = volume.Schedule(grid, lights, handle); }
            ScheduleMesh();
            JobHandle.ScheduleBatchedJobs();
        }

        void ScheduleMesh()
        {
            int3 n = (grid.dims + settings.chunk - 1) / settings.chunk;
            chunkCount = n.x * n.y * n.z;
            long bytes = (long)chunkCount * sizeof(ChunkOutput);
            outputs = (ChunkOutput*)UnsafeUtility.Malloc(bytes, 16, Allocator.Persistent);
            UnsafeUtility.MemClear(outputs, bytes);
            var all = new NativeArray<JobHandle>(chunkCount, Allocator.Temp);
            for (int i = 0; i < chunkCount; i++)
            {
                int3 c = new int3(i % n.x, i / n.x % n.y, i / (n.x * n.y));
                int3 lo = c * settings.chunk;
                all[i] = new MeshChunkJob { mats = grid.mats, dist = grid.dist, dims = grid.dims, lo = lo, hi = math.min(lo + settings.chunk, grid.dims), origin = grid.origin, cell = grid.cell, output = outputs + i }.Schedule(handle);
            }
            handle = JobHandle.CombineDependencies(all);
            all.Dispose();
        }

        void ScheduleLight()
        {
            var src = settings.litBy != null ? settings.litBy.grid : grid;
            var vol = settings.litBy != null ? settings.litBy.volume : volume;
            var lamp = settings.litBy != null ? litByLights : lights;
            var all = new NativeArray<JobHandle>(chunkCount, Allocator.Temp);
            for (int i = 0; i < chunkCount; i++)
                all[i] = new LightVerticesJob
                {
                    verts = outputs[i].verts.ptr, mats = src.mats, dims = src.dims, origin = src.origin, cell = src.cell, lights = lamp,
                    ambient = vol != null ? vol.light : noAmbient, ambDims = vol != null ? vol.dims : 0, ambCell = vol != null ? vol.cell : 1,
                    aoRadius = settings.aoRadius, toGrid = settings.litBy != null ? settings.toLitBy : float4x4.identity
                }.Schedule(outputs[i].verts.length, 128);
            handle = JobHandle.CombineDependencies(all);
            all.Dispose();
            JobHandle.ScheduleBatchedJobs();
        }

        NativeArray<VoxelLight> litByLights;
        public VoxelBuild LitWith(List<VoxelLight> l) { litByLights = new NativeArray<VoxelLight>(l.ToArray(), Allocator.Persistent); return this; }

        /// <summary>Advances the build. Returns true once <see cref="Result"/> is ready.</summary>
        public bool Poll()
        {
            if (stage == 2) return true;
            if (!handle.IsCompleted) return false;
            handle.Complete();
            if (stage == 0) { stage = 1; ScheduleLight(); return false; }
            Upload();
            stage = 2;
            return true;
        }

        public VoxelModel Complete() { while (!Poll()) handle.Complete(); return Result; }

        void Upload()
        {
            var model = new VoxelModel { name = recipe.name, cell = settings.cell };
            bool first = true;
            for (int i = 0; i < chunkCount; i++)
            {
                ref ChunkOutput o = ref outputs[i];
                if (o.verts.length == 0) continue;
                var mesh = new Mesh { name = recipe.name + "_" + i };
                const MeshUpdateFlags F = MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontNotifyMeshUsers;
                mesh.SetVertexBufferParams(o.verts.length, Layout);
                mesh.SetVertexBufferData(View(o.verts.ptr, o.verts.length), 0, 0, o.verts.length, 0, F);
                int total = o.opaque.length + o.glass.length;
                mesh.SetIndexBufferParams(total, IndexFormat.UInt32);
                if (o.opaque.length > 0) mesh.SetIndexBufferData(View(o.opaque.ptr, o.opaque.length), 0, 0, o.opaque.length, F);
                if (o.glass.length > 0) mesh.SetIndexBufferData(View(o.glass.ptr, o.glass.length), 0, o.opaque.length, o.glass.length, F);
                mesh.subMeshCount = o.glass.length > 0 ? 2 : 1;
                mesh.SetSubMesh(0, new SubMeshDescriptor(0, o.opaque.length), F);
                if (o.glass.length > 0) mesh.SetSubMesh(1, new SubMeshDescriptor(o.opaque.length, o.glass.length), F);
                var b = new Bounds(); b.SetMinMax(o.min, o.max);
                mesh.bounds = b;
                mesh.UploadMeshData(!settings.keepReadable);
                if (first) { model.bounds = b; first = false; } else model.bounds.Encapsulate(b);
                model.triangles += total / 3; model.vertices += o.verts.length;
                model.chunks.Add(mesh);
            }
            if (settings.keepGrid) { model.grid = grid; grid = null; model.volume = volume; volume = null; }
            Result = model;
            Dispose();
        }

        static NativeArray<T> View<T>(T* p, int n) where T : unmanaged
        {
            var a = NativeArrayUnsafeUtility.ConvertExistingDataToNativeArray<T>(p, n, Allocator.None);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            NativeArrayUnsafeUtility.SetAtomicSafetyHandle(ref a, AtomicSafetyHandle.GetTempUnsafePtrSliceHandle());
#endif
            return a;
        }

        public void Dispose()
        {
            handle.Complete();
            if (outputs != null)
            {
                for (int i = 0; i < chunkCount; i++) outputs[i].Free();
                UnsafeUtility.Free(outputs, Allocator.Persistent); outputs = null;
            }
            grid?.Dispose(); grid = null; volume?.Dispose(); volume = null;
            if (ops.IsCreated) ops.Dispose();
            if (lights.IsCreated) lights.Dispose();
            if (noAmbient.IsCreated) noAmbient.Dispose();
            if (litByLights.IsCreated) litByLights.Dispose();
        }
    }
}
