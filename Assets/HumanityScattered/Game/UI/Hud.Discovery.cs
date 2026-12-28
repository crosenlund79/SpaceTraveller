using HumanityScattered.Data;
using HumanityScattered.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace HumanityScattered.UI
{
    /// <summary>The certificate that comes with equipment of the last class, and the blink of the echo keel.</summary>
    public sealed partial class Hud
    {
        RectTransform card; CanvasGroup cardFade; Text cardName; Image blink; float cardUntil, blinkAt = -9; public bool CardShown => card && card.gameObject.activeSelf; static readonly Color Strange = new Color(0.8f, 0.6f, 1f);

        void InitDiscovery()
        {
            blink = Ui.Fill(Ui.Box(root, new Color(0.85f, 0.8f, 1, 0), "Echo")); blink.gameObject.SetActive(false); card = Ui.Place(Ui.Node("Certificate", root), new Vector2(.5f, 1), new Vector2(0, -210), new Vector2(520, 176)); cardFade = card.gameObject.AddComponent<CanvasGroup>(); Ui.Fill(Ui.Box(card, new Color(0.03f, 0.025f, 0.05f, 0.88f))); Ui.Place(Ui.Box(card, Strange), new Vector2(0, 1), Vector2.zero, new Vector2(520, 3)); Ui.Place(Ui.Box(card, Strange), Vector2.zero, Vector2.zero, new Vector2(520, 3));
            Text L(string s, float y, int size, Color c, Ui.Face f) => Ui.Place(Ui.Label(card, s, size, c, TextAnchor.MiddleCenter, f), new Vector2(.5f, 1), new Vector2(0, y), new Vector2(490, 34)); cardName = L("", -12, 20, Tone.Text, Ui.Face.Heading); L(Discoveries.Certificate[0], -50, 32, Strange, Ui.Face.Bold); L(Discoveries.Certificate[1], -92, 21, Tone.Text, Ui.Face.Body); L(Discoveries.Certificate[2], -124, 21, Tone.Text, Ui.Face.Body); card.gameObject.SetActive(false);
        }
        public void Certify(ModuleDefinition m) { cardName.text = m.displayName.ToUpperInvariant(); cardUntil = GameClock.Now + 9; cardFade.alpha = 0; card.gameObject.SetActive(true); }
        public void Blink() { blinkAt = GameClock.Now; blink.gameObject.SetActive(true); }
        void TickDiscovery()
        {
            float now = GameClock.Now; if (blink.gameObject.activeSelf) { float a = 1 - (now - blinkAt) / 0.7f; blink.color = new Color(0.85f, 0.8f, 1, Mathf.Max(0, a * a) * 0.8f); if (a <= 0) blink.gameObject.SetActive(false); }
            if (!card.gameObject.activeSelf) return; cardFade.alpha = Mathf.MoveTowards(cardFade.alpha, now < cardUntil && !g.menus.NeedsCursor ? 1 : 0, GameClock.Delta * 3); if (now > cardUntil && cardFade.alpha <= 0) card.gameObject.SetActive(false);
        }
    }
}
