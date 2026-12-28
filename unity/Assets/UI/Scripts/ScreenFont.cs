using TMPro;
using UnityEngine;

/// <summary>
/// Gives every text on a screen the game font. The TMP font is built once from the TTF and shared by all screens.
/// Prefabs keep the default TMP font in the Editor, so the screens still work if the TTF is missing.
/// </summary>
public sealed class ScreenFont : MonoBehaviour
{
    [SerializeField] private Font font;

    private static TMP_FontAsset shared;

    private void Awake()
    {
        if (shared == null && font != null)
        {
            shared = TMP_FontAsset.CreateFontAsset(font);
            if (shared != null)
            {
                shared.name = "Game font";
                shared.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,:;!?'()/-%+*");
            }
        }
        if (shared == null)
        {
            return;
        }
        foreach (TMP_Text text in GetComponentsInChildren<TMP_Text>(true))
        {
            text.font = shared;
        }
    }
}
