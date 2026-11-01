namespace SmartLiving.Api.Features.Maintenance;

public static class UploadExtensions
{
    /// <summary>Opens the uploaded files for the handler and closes them once <paramref name="action"/> has finished.</summary>
    public static async Task<T> WithUploadsAsync<T>(this IEnumerable<IFormFile>? files,
        Func<IReadOnlyList<UploadedFile>, Task<T>> action)
    {
        var streams = new List<Stream>();
        try
        {
            var uploads = new List<UploadedFile>();
            foreach (var file in files ?? [])
            {
                var stream = file.OpenReadStream();
                streams.Add(stream);
                uploads.Add(new UploadedFile(file.FileName, file.ContentType ?? string.Empty, file.Length, stream,
                    await ImageSignature.DetectAsync(stream)));
            }
            return await action(uploads);
        }
        finally
        {
            foreach (var stream in streams)
            {
                await stream.DisposeAsync();
            }
        }
    }
}
