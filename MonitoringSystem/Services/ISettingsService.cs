using MonitoringSystem.Models;

namespace MonitoringSystem.Services;

public interface ISettingsService
{
    AppSettings Load();
    void Save(AppSettings settings);
}
