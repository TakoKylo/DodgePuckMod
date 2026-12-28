using System.Linq;
using UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dodgeball
{
    /// <summary>
    /// The game's own toasts, the glass messages it slides in from the right, as the look of everything
    /// dodgeball puts on the screen, but smaller and clearer: these are there all the time, in the middle
    /// of a game. Made from the game's toast asset, so it follows whatever the game makes of it.
    /// </summary>
    internal static class Glass
    {
        private const float Clearness = 0.4f;       // how much is left of the glass: its blur and its colour

        private static readonly ToastTone[] Tones = (ToastTone[])System.Enum.GetValues(typeof(ToastTone));

        private static UIToasts Toasts => Managers.UI ? Managers.UI.GetComponent<UIToasts>() : null;

        public static bool Ready => Toasts && Toasts.toastAsset;

        /// <summary>A real toast. It slides in when it is added to the screen, and stays until <see cref="Exit"/>.</summary>
        public static Toast Toast(string text, ToastTone tone, int size, out VisualElement panel)
        {
            var toast = new Toast(Toasts, Toasts.toastAsset.Instantiate(), "dodgeball", text, tone, float.PositiveInfinity, null);
            panel = Slim(toast.VisualElement, 4, 10, "ContentLabel");
            Letter(panel.Q<Label>("ContentLabel"), size);
            // While it slides in it is not in the stack, and only this keeps it at the edge.
            toast.VisualElement.Q("Toast").style.right = 0;
            return toast;
        }

        public static void Exit(Toast toast)
        {
            // On its way out it is put at a place on the screen, and would be stretched from there to the edge.
            toast.VisualElement.Q("Toast").style.right = StyleKeyword.Null;
            toast.Exit();
        }

        /// <summary>The glass of a toast, with nothing in it. Add <paramref name="outer"/> to the screen and fill the panel.</summary>
        public static VisualElement Panel(out VisualElement outer, float high, float wide)
        {
            outer = Toasts.toastAsset.Instantiate();
            return Slim(outer, high, wide);
        }

        /// <summary>No larger than what is in it, without the icon, and only a thin glass behind that.</summary>
        /// <param name="keep">The one part of the toast that is wanted.</param>
        private static VisualElement Slim(VisualElement toast, float high, float wide, string keep = null)
        {
            toast.Q("Toast").style.width = StyleKeyword.Auto;      // all of the game's are equally wide
            var panel = toast.Q("ToastPanel");
            foreach (var part in panel.Children().Where(c => c.name != keep).ToList()) part.style.display = DisplayStyle.None;
            var style = panel.style;
            style.paddingTop = style.paddingBottom = high;
            style.paddingLeft = style.paddingRight = wide;
            style.minWidth = style.minHeight = 0;
            style.width = style.height = StyleKeyword.Auto;
            if (panel is UI.Panel glass) glass.Shadow = false;
            // The game only puts its layers in once the panel has a size, and may take them out again.
            panel.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                foreach (var layer in panel.hierarchy.Children())
                    if (layer.name == "Blur" || layer.name == "Backdrop" || layer.name == "Dots") layer.style.opacity = Clearness;
            });
            return panel;
        }

        private static void Letter(Label label, int size)
        {
            var style = label.style;
            style.fontSize = size;
            style.paddingTop = style.paddingBottom = style.paddingLeft = style.paddingRight = 0;
            style.marginTop = style.marginBottom = style.marginLeft = style.marginRight = 0;
            style.minHeight = 0;
            style.whiteSpace = WhiteSpace.NoWrap;
            // The game does the same with small letters that have no real background.
            style.textShadow = new TextShadow { blurRadius = 4f, color = new Color(0f, 0f, 0f, 0.8f) };
        }

        /// <summary>A label in the toast's own lettering.</summary>
        public static Label Label(VisualElement panel, string text, int size)
        {
            var label = new Label(text) { enableRichText = true, pickingMode = PickingMode.Ignore };
            foreach (var name in panel.Q<Label>("ContentLabel").GetClasses()) label.AddToClassList(name);
            Letter(label, size);
            return label;
        }

        public static void SetTone(VisualElement panel, ToastTone tone)
        {
            foreach (var other in Tones) panel.EnableInClassList(other.ToString().ToLowerInvariant(), other == tone);
        }
    }
}
