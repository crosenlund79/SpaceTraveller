using HumanityScattered.Audio;
using UnityEngine;
using UnityEngine.UI;

namespace HumanityScattered.UI
{
    /// <summary>Subtitles: what the companion says, apart from the messages of the ship.</summary>
    public sealed partial class Hud
    {
        Text speech, speaker; Image speechPlate; float speechFrom, speechUntil; Color speechColor;
        /// <summary>The subtitle on the screen now, or an empty text.</summary>
        public string Spoken => speechPlate && speechPlate.gameObject.activeSelf ? speech.text : "";

        void InitSpeech()
        {
            speechPlate = Ui.Place(Ui.Box(root, new Color(0.01f, 0.015f, 0.02f, 0), "Subtitles"), new Vector2(.5f, 0), new Vector2(0, 70), new Vector2(900, 74)); speaker = Ui.Place(Ui.Label(speechPlate.transform, "COMPANION", 14, Tone.Info, TextAnchor.MiddleCenter, Ui.Face.Heading), new Vector2(.5f, 1), new Vector2(0, -7), new Vector2(300, 18)); speech = Ui.Place(Ui.Label(speechPlate.transform, "", 24, Tone.Text, TextAnchor.UpperCenter), new Vector2(.5f, 1), new Vector2(0, -26), new Vector2(1060, 64)); speech.horizontalOverflow = HorizontalWrapMode.Wrap; Ui.Shadow(speech); Ui.Shadow(speaker); speechPlate.gameObject.SetActive(false);
        }

        public void Subtitle(string text, float until, Urgency u)
        {
            if (!g.settings.subtitles) return; speech.text = text; speechFrom = GameClock.Now; speechUntil = until + 0.4f; speechColor = u == Urgency.Warning ? Tone.Bad : u == Urgency.Important ? Tone.Accent : Tone.Info; speechPlate.gameObject.SetActive(true); float w = Mathf.Min(1060, speech.preferredWidth); ((RectTransform)speech.transform).sizeDelta = new Vector2(Mathf.Max(w + 4, 200), 64); speechPlate.rectTransform.sizeDelta = new Vector2(Mathf.Max(w, 200) + 60, 38 + speech.preferredHeight);
        }

        void TickSpeech()
        {
            if (!speechPlate.gameObject.activeSelf) return; float now = GameClock.Now, a = Mathf.Clamp01((now - speechFrom) * 5) * Mathf.Clamp01((speechUntil - now) * 3); if (now > speechUntil || !g.settings.subtitles) { speechPlate.gameObject.SetActive(false); return; }
            speechPlate.color = new Color(0.01f, 0.015f, 0.02f, 0.9f * a); speech.color = Tone.Text.A(a); speaker.color = speechColor.A(a); Set(speechPlate, new Vector2(0, g.menus.NeedsCursor ? 16 : 70));
        }
    }
}
