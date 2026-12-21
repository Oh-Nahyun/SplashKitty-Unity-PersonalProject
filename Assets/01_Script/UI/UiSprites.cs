using SplashKitty.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace SplashKitty.UI
{
    public static class UiSprites
    {
        public static void Apply(VisualElement element, ArtCatalog art, string key)
        {
            if (element == null) return;

            Sprite sprite = art != null ? art.Get(key) : null;

            if (sprite == null)
            {
                element.style.display = DisplayStyle.None;
                return;
            }

            element.style.backgroundImage = new StyleBackground(sprite);
        }
    }
}
