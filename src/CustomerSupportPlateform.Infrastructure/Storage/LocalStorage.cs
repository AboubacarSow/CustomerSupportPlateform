using Microsoft.AspNetCore.Http;

namespace CustomerSupportPlateform.Infrastructure.Storage;


internal class LocalStorage : ILocalStorage
{
    private readonly string localstoragefolder = "data/localblob";
    private readonly string englishFolder = "en";
    private readonly string turkishFolder = "tr";
    private readonly string _root;

    public LocalStorage()
    {
        _root = Path.Combine(Directory.GetCurrentDirectory(), localstoragefolder);
        if (!Directory.Exists(_root))
            Directory.CreateDirectory(_root);
    }

    private string LanguageFolder(Language language) =>
        Path.Combine(_root, language == Language.Turkish ? turkishFolder : englishFolder);

    public async Task<string> UploadFileToTempAsync(IFormFile file, Language language)
    {
        var folder = LanguageFolder(language);
        Directory.CreateDirectory(folder);

        // Never trust the client-supplied name: keep only the extension and generate the file name.
        var extension = Path.GetExtension(file.FileName);
        var safeName = $"{Guid.NewGuid():N}{extension}";
        var path = Path.Combine(folder, safeName);

        await using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await file.CopyToAsync(stream);

        return path;
    }

    public bool IsFileAlreadyExists(string fileName, Language language)
    {
        var folder = LanguageFolder(language);
        var path = Path.Combine(folder, Path.GetFileName(fileName));
        return File.Exists(path);
    }

    public void ClearDocumentFromTemp(string path)
    {
        if (File.Exists(path))
            File.Delete(path);
    }
}
