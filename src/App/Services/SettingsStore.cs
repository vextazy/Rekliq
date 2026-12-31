namespace Rekliq.App.Services;

public sealed class SettingsStore(string path)
{
    public AppSettings Load() => JsonFile.Load<AppSettings>(path);
    public void Save(AppSettings settings) => JsonFile.Save(path, settings);
}
