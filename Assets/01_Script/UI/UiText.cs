using UnityEngine.UIElements;

namespace SplashKitty.UI
{
    public static class UiText
    {
        public static void SetIfChanged(TextElement element, string text)
        {
            if (element.text != text)
            {
                element.text = text;
            }
        }
    }
}
