using System.Diagnostics;
using System.Windows.Input;
using WeatherStation.Models;
using WeatherStation.Services;

namespace WeatherStation.ViewModels;

public class ProfileViewModel : BaseViewModel
{
    private readonly ISettingsService _settingsService;
    private readonly IProfileImageService _images;

    private AppSettings _settings = new();
    private ImageSource? _avatarImage;
    private string? _statusMessage;
    private bool _isBusy;

    public ProfileViewModel(ISettingsService settingsService, IProfileImageService images)
    {
        _settingsService = settingsService;
        _images = images;

        ChooseCommand = new Command(async () => await ChooseAsync());
        RemoveCommand = new Command(async () => await RemoveAsync());
    }

    // ---- State the card binds to ----

    public ICommand ChooseCommand { get; }
    public ICommand RemoveCommand { get; }

    public ImageSource? AvatarImage => _avatarImage;
    public bool HasAvatar => _avatarImage is not null;
    public string ChooseText => HasAvatar ? "Change photo" : "Choose photo";

    public string? StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (SetProperty(ref _statusMessage, value))
            {
                OnPropertyChanged(nameof(HasStatus));
            }
        }
    }

    public bool HasStatus => !string.IsNullOrEmpty(StatusMessage);

    // ---- Actions ----

    public async Task InitializeAsync()
    {
        try
        {
            _settings = await _settingsService.GetAsync();

            // The saved file may have been deleted since last time; forget it rather than show a broken image.
            if (_settings.AvatarFileName is not null && _images.GetPath(_settings.AvatarFileName) is null)
            {
                _settings.AvatarFileName = null;
                await _settingsService.SaveAsync();
            }

            ShowAvatar();
            StatusMessage = null;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Could not load the profile photo: {ex}");
            StatusMessage = "Your profile photo could not be loaded.";
        }
    }

    private async Task ChooseAsync()
    {
        if (_isBusy)
        {
            return;
        }

        _isBusy = true;
        try
        {
            var newFile = await _images.PickAndSaveAsync();
            if (newFile is null)
            {
                return; // the user cancelled the picker
            }

            var oldFile = _settings.AvatarFileName;
            _settings.AvatarFileName = newFile;

            try
            {
                await _settingsService.SaveAsync();
            }
            catch
            {
                // Put everything back so the screen, the settings and the files agree.
                _settings.AvatarFileName = oldFile;
                _images.Delete(newFile);
                throw;
            }

            _images.Delete(oldFile);
            ShowAvatar();
            StatusMessage = null;
        }
        catch (InvalidOperationException ex)
        {
            StatusMessage = ex.Message; // a friendly message from the image service
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Could not set the profile photo: {ex}");
            StatusMessage = "The photo could not be saved. Please try another image.";
        }
        finally
        {
            _isBusy = false;
        }
    }

    private async Task RemoveAsync()
    {
        var oldFile = _settings.AvatarFileName;
        if (oldFile is null)
        {
            return;
        }

        _settings.AvatarFileName = null;

        try
        {
            await _settingsService.SaveAsync();
            _images.Delete(oldFile);
            StatusMessage = null;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Could not remove the profile photo: {ex}");
            _settings.AvatarFileName = oldFile;
            StatusMessage = "The photo could not be removed.";
        }

        ShowAvatar();
    }

    private void ShowAvatar()
    {
        var path = _images.GetPath(_settings.AvatarFileName);
        _avatarImage = path is null ? null : ImageSource.FromFile(path);
        OnPropertyChanged(string.Empty);
    }
}