using BLREdit.API.Export;
using BLREdit.Export;
using BLREdit.Game;
using BLREdit.Game.Proxy;
using BLREdit.Import;
using BLREdit.UI;

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace BLREdit;

public static class DataStorage
{
    #region Fields
    private static ObservableCollection<BLRClient>? _gameClients;
    private static ObservableCollection<BLRServer>? _servers;
    private static Dictionary<string, BLRProfileSettingsWrapper>? _profileSettings;
    private static ObservableCollection<ShareableProfile>? _shareableProfiles;
    private static ObservableCollection<ShareableLoadout>? _shareableLoadouts;
    private static ObservableCollection<BLRLoadoutStorage>? _blrProfile;
    private static BLREditSettings? _settings;
    private static ObservableCollection<ProxyModule>? _cachedModules;
	private static ObservableCollection<BLRPlaylist>? _playlists;
	private static ObservableCollection<CustomModule>? _customModules;
	#endregion Fields

	#region Locks
	private static readonly object cachedModulesLock = new();
	private static readonly object gameClientsLock = new();
    private static readonly object serverListLock = new();
    private static readonly object profileSettingLock = new();
    private static readonly object shareableLock = new();
    private static readonly object shareableLoadoutLock = new();
    private static readonly object loadoutLock = new();
    private static readonly object settingsLock = new();
    private static readonly object playlistLock = new();
	private static readonly object customModulesLock = new();
	#endregion Locks

	#region Properties

	public static Collection<BLRMap> Maps { get; } = IOResources.DeserializeFile<Collection<BLRMap>>($"Assets\\json\\maps.json") ?? [];
    public static Collection<BLRMode> Modes { get; } = IOResources.DeserializeFile<Collection<BLRMode>>($"Assets\\json\\modes.json") ?? [];

	public static ObservableCollection<ProxyModule> CachedModules { get { lock(cachedModulesLock) { _cachedModules ??= IOResources.DeserializeFile<ObservableCollection<ProxyModule>>($"ModuleCache.json") ?? []; } return _cachedModules; } }
	public static ObservableCollection<CustomModule> CustomModules { get { lock (customModulesLock) { _customModules ??= IOResources.DeserializeFile<ObservableCollection<CustomModule>>($"CustomModules.json") ?? []; } return _customModules; } }
    public static ObservableCollection<BLRClient> GameClients { get { lock (gameClientsLock) { _gameClients ??= IOResources.DeserializeFile<ObservableCollection<BLRClient>>($"GameClients.json") ?? []; } return _gameClients; } }
    public static ObservableCollection<BLRServer> ServerList { get { lock (serverListLock) { _servers ??= IOResources.DeserializeFile<ObservableCollection<BLRServer>>($"ServerList.json") ?? []; } return _servers; } }
    public static Dictionary<string, BLRProfileSettingsWrapper> ProfileSettings { get { lock (profileSettingLock) { _profileSettings ??= IOResources.DeserializeFile<Dictionary<string, BLRProfileSettingsWrapper>>($"PlayerSettings.json") ?? []; } return _profileSettings; } }
    public static ObservableCollection<ShareableProfile> ShareableProfiles { get { lock (shareableLock) { _shareableProfiles ??= ExportSystem.LoadShareableProfiles(); } return _shareableProfiles; } }
    public static ObservableCollection<ShareableLoadout> ShareableLoadouts { get { lock (shareableLoadoutLock) { _shareableLoadouts ??= ExportSystem.LoadShareableLoadouts(); } return _shareableLoadouts; } }
    public static ObservableCollection<BLRLoadoutStorage> Loadouts { get { lock (loadoutLock) { _blrProfile ??= ExportSystem.LoadStorage(); } return _blrProfile; } }
    public static ObservableCollection<BLRPlaylist> Playlists { get { lock (playlistLock) { _playlists ??= IOResources.DeserializeFile<ObservableCollection<BLRPlaylist>>($"Playlists.json") ?? []; } return _playlists; } }
    public static BLREditSettings Settings { get { lock (settingsLock) { _settings ??= LoadBLREditSettings(); } return _settings; } set { _settings = value; } }
    #endregion Properties

    public static int FindIn<T>(IList<T> list, T? item)
    {
        if (list is null) { LoggingSystem.FatalLog("List is null"); return -1; }
        if (item is null) { return -1; }
        for (int i = 0; i < list.Count; i++)
        {
            if ((object)item == list[i] as object) return i;
        }
        return -1;
    }

    public static void Save()
    {
        foreach(var loadout in Loadouts) {
            loadout.BLR.WriteToBackingStructure();
        }
        while (!IOResources.SerializeFile($"PlayerSettings.json", _profileSettings)                         && LoggingSystem.MessageLog("Failed to save Player Settings!\nMake sure no other instance of BLREdit is still running! or Antivirus that is scanning PlayerSettings.json\nPress Yes to retry or No to skip", "Info", System.Windows.MessageBoxButton.YesNo)) { };
		while (!IOResources.SerializeFile($"CustomModules.json", _customModules)                            && LoggingSystem.MessageLog("Failed to save Custom Module List!\nMake sure no other instance of BLREdit is still running! or Antivirus that is scanning CustomModules.json\nPress Yes to retry or No to skip", "Info", System.Windows.MessageBoxButton.YesNo)) { };
		while (!IOResources.SerializeFile($"{IOResources.PROFILE_DIR}loadoutList.json", _shareableLoadouts) && LoggingSystem.MessageLog("Failed to save Loadout List!\nMake sure no other instance of BLREdit is still running! or Antivirus that is scanning Profiles\\loadoutList.json\nPress Yes to retry or No to skip", "Info", System.Windows.MessageBoxButton.YesNo)) { };
        while (!IOResources.SerializeFile($"GameClients.json", _gameClients)                                && LoggingSystem.MessageLog("Failed to save Game Clients!\nMake sure no other instance of BLREdit is still running! or Antivirus that is scanning GameClients.json\nPress Yes to retry or No to skip", "Info", System.Windows.MessageBoxButton.YesNo)) { };
        while (!IOResources.SerializeFile($"ServerList.json", _servers)                                     && LoggingSystem.MessageLog("Failed to save Server List!\nMake sure no other instance of BLREdit is still running! or Antivirus that is scanning ServerList.json\nPress Yes to retry or No to skip", "Info", System.Windows.MessageBoxButton.YesNo)) { };
        while (!IOResources.SerializeFile($"ModuleCache.json", _cachedModules)                              && LoggingSystem.MessageLog("Failed to save Module Cache!\nMake sure no other instance of BLREdit is still running! or Antivirus that is scanning ModuleCache.json\nPress Yes to retry or No to skip", "Info", System.Windows.MessageBoxButton.YesNo)) { };

        if (_playlists is not null)
        {
            BLRPlaylist[] tempArray = new BLRPlaylist[_playlists.Count];
            _playlists.CopyTo(tempArray, 0);
            var playlist = new List<BLRPlaylist>(tempArray);
            foreach (var defPlaylist in BLRPlaylist.DefaultPlaylists)
            {
                playlist.Remove(defPlaylist);
            }
            while (!IOResources.SerializeFile($"Playlists.json", playlist) && LoggingSystem.MessageLog("Failed to save Playlists!\nMake sure no other instance of BLREdit is still running! or Antivirus that is scanning the Playlists.json\nPress Yes to retry or No to skip", "Info", System.Windows.MessageBoxButton.YesNo)) { };
        }
        
        BLREditSettings.Save();
    }

    private static BLREditSettings LoadBLREditSettings()
    { 
        var settings = IOResources.DeserializeFile<BLREditSettings>($"{IOResources.SETTINGS_FILE}") ?? new();

        if (!BLREditSettings.AvailableBLReviveVersions.Contains(settings.SelectedBLReviveVersion))
        {
            settings.SelectedBLReviveVersion = BLREditSettings.AvailableBLReviveVersions.First();
        }

        if (!BLREditSettings.AvailableBLREditVersions.Contains(settings.SelectedBLREditVersion))
        {
            settings.SelectedBLREditVersion = BLREditSettings.AvailableBLREditVersions.First();
        }

        if (!BLREditSettings.AvailableSDKTypes.Contains(settings.SelectedSDKType))
        {
            settings.SelectedSDKType = BLREditSettings.AvailableSDKTypes.First();
        }

        return settings;
    }
}
