using System.Diagnostics;

namespace WeatherStation.Services;

public interface IProfileImageService
{
    // Lets the user pick an image and copies it into the app data folder.
    // Returns the saved file name, or null if the user cancelled.
    // Throws InvalidOperationException with a user-friendly message if the image can't be used.
    Task<string?> PickAndSaveAsync();

    // Full path for a saved file name, or null if there is none or the file is missing.
    string? GetPath(string? fileName);

    // Best-effort delete; never throws.
    void Delete(string? fileName);
}

public class ProfileImageService : IProfileImageService
{
    private const long MaxBytes = 10 * 1024 * 1024;
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp"];

    public async Task<string?> PickAndSaveAsync()
    {
        var picked = await FilePicker.Default.PickAsync(new PickOptions
        {
            PickerTitle = "Choose a profile photo",
            FileTypes = FilePickerFileType.Images
        });

        if (picked is null)
        {
            return null; // cancelled
        }

        // Some Android sources give a name with no extension; default to .jpg in that case.
        var extension = Path.GetExtension(picked.FileName).ToLowerInvariant();
        if (extension.Length == 0)
        {
            extension = ".jpg";
        }
        else if (!AllowedExtensions.Contains(extension))
        {
            throw new InvalidOperationException("Please choose a JPG, PNG, GIF, BMP or WebP image.");
        }

        await using var source = await picked.OpenReadAsync();

        if (source.CanSeek && source.Length > MaxBytes)
        {
            throw new InvalidOperationException("That image is larger than 10 MB. Please choose a smaller one.");
        }

        // A new name each time means the Image control never shows a stale cached copy.
        var fileName = $"avatar_{Guid.NewGuid():N}{extension}";
        var path = Path.Combine(FileSystem.AppDataDirectory, fileName);

        try
        {
            await using (var target = File.Create(path))
            {
                await source.CopyToAsync(target);
            }

            if (new FileInfo(path).Length > MaxBytes)
            {
                throw new InvalidOperationException("That image is larger than 10 MB. Please choose a smaller one.");
            }
        }
        catch
        {
            Delete(fileName); // don't leave a half-written file behind
            throw;
        }

        return fileName;
    }

    public string? GetPath(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return null;
        }

        // GetFileName strips any folder parts, so a hand-edited settings file can't point outside the app folder.
        var path = Path.Combine(FileSystem.AppDataDirectory, Path.GetFileName(fileName));
        return File.Exists(path) ? path : null;
    }

    public void Delete(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return;
        }

        try
        {
            var path = Path.Combine(FileSystem.AppDataDirectory, Path.GetFileName(fileName));
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"Could not delete {fileName}: {ex.Message}");
        }
    }
}