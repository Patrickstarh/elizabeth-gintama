using System;
using System.IO;
using System.Security;
using Microsoft.Win32;

namespace ElizabethDesktopPet
{
    internal sealed class PetPreferences
    {
        private const string KeyPath = @"Software\ElizabethDesktopPet";

        internal PlacardLanguage Language = PlacardLanguage.Japanese;
        internal Headwear Look;
        internal bool Umbrella;
        internal bool HideInFullscreen;
        internal int CornerWaitMinutes = 1;

        internal static PetPreferences Load()
        {
            var preferences = new PetPreferences();
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(KeyPath))
                {
                    if (key == null)
                        return preferences;

                    preferences.Language = ReadChoice(key, "PlacardLanguage", preferences.Language);
                    preferences.Look = ReadChoice(key, "Headwear", preferences.Look);
                    if (!KatsuraHair.Enabled && preferences.Look == Headwear.Katsura)
                        preferences.Look = Headwear.None;
                    preferences.Umbrella = ReadNumber(key, "Umbrella", 0) == 1;
                    preferences.HideInFullscreen = ReadNumber(key, "HideInFullscreen", 0) == 1;
                    preferences.CornerWaitMinutes = ReadNumber(key, "CornerWaitMinutes", 1);
                }
            }
            catch (UnauthorizedAccessException) { }
            catch (SecurityException) { }
            catch (IOException) { }

            return preferences;
        }

        internal void Save()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(KeyPath))
                {
                    if (key == null)
                        return;

                    key.SetValue("PlacardLanguage", Language.ToString());
                    key.SetValue("Headwear", Look.ToString());
                    key.SetValue("Umbrella", Umbrella ? 1 : 0);
                    key.SetValue("HideInFullscreen", HideInFullscreen ? 1 : 0);
                    key.SetValue("CornerWaitMinutes", CornerWaitMinutes);
                }
            }
            catch (UnauthorizedAccessException) { }
            catch (SecurityException) { }
            catch (IOException) { }
        }

        private static T ReadChoice<T>(RegistryKey key, string name, T fallback) where T : struct
        {
            T choice;
            return Enum.TryParse(key.GetValue(name) as string, out choice) && Enum.IsDefined(typeof(T), choice)
                ? choice : fallback;
        }

        private static int ReadNumber(RegistryKey key, string name, int fallback)
        {
            object value = key.GetValue(name);
            return value is int && (int)value >= 0 ? (int)value : fallback;
        }
    }
}
