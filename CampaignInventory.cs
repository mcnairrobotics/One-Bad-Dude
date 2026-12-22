using UnityEngine;

internal static class CampaignInventory
{
    public static readonly bool Enabled = false;
    public const int DefaultAmmo = 10;
    public const int DefaultMagic = 0;
    private const string AmmoKey = "CampaignAmmo";
    private const string MagicKey = "CampaignMagic";

    public static int Ammo => PlayerPrefs.GetInt(AmmoKey, DefaultAmmo);
    public static int Magic => PlayerPrefs.GetInt(MagicKey, DefaultMagic);

    public static void ResetForNewGame() => Save(DefaultAmmo, DefaultMagic);

    public static void Save(int ammo, int magic)
    {
        if (!Enabled)
            return;

        PlayerPrefs.SetInt(AmmoKey, ammo > 0 ? ammo : DefaultAmmo);
        PlayerPrefs.SetInt(MagicKey, Mathf.Max(0, magic));
        PlayerPrefs.Save();
    }
}
