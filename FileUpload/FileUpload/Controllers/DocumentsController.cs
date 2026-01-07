using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using System.Threading;

namespace FileUpload.Controllers
{
    /// <summary>
    /// Samples taken from
    /// https://learn.microsoft.com/en-us/aspnet/core/mvc/models/file-uploads?view=aspnetcore-8.0
    /// https://stackoverflow.com/questions/62502286/uploading-and-downloading-large-files-in-asp-net-core-3-1
    /// https://github.com/jbogard/Docs/tree/master/aspnetcore/mvc/models/file-uploads
    /// https://github.com/dotnet/AspNetCore.Docs/tree/main/aspnetcore/mvc/models/file-uploads/samples/9.x/FileManagerSample
    /// </summary>
    [ApiController]
    [Route("[controller]")]
    public class DocumentsController : ControllerBase
    {
        private readonly ILogger _logger;

        private const long MaxBufferedFileSize = 10L * 1024L * 1024L; // 10mb, adjust to your need
        private const long MaxStreamedFileSize = 10L * 1024L * 1024L * 1024L; // 10GB, adjust to your need

        public DocumentsController(ILogger<DocumentsController> logger)
        {
            _logger = logger;
        }

        [HttpPost]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(MaxBufferedFileSize)]
        [RequestFormLimits(MultipartBodyLengthLimit = MaxBufferedFileSize)]
        [Route("BufferedSingleFile")]
        public async Task<ActionResult> UploadBufferedSingleFile(IFormFile formFile, CancellationToken cancellationToken)
        {
            Result<string> result = await SaveFile(formFile, cancellationToken);

            if (!result.Success)
                return BadRequest(result.Error);

            _logger.LogInformation("Uploaded File: {0}", result.Value);
            return Ok();
        }

        [HttpPost]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(MaxBufferedFileSize)]
        [RequestFormLimits(MultipartBodyLengthLimit = MaxBufferedFileSize)]
        [Route("BufferedMultipleFiles")]
        public async Task<ActionResult> UploadBufferedMultipleFiles(IEnumerable<IFormFile> formFiles, CancellationToken cancellationToken)
        {
            foreach (IFormFile formFile in formFiles)
            {
                Result<string> result = await SaveFile(formFile, cancellationToken);

                if (!result.Success)
                    _logger.LogInformation("Failed Upload File: {0}", result.Error);

                _logger.LogInformation("Uploaded File: {0}", result.Value);
            }
            return Ok();
        }


        [HttpPost]
        [Consumes("multipart/form-data")]
        [DisableFormValueModelBinding]
        [RequestSizeLimit(MaxStreamedFileSize)]
        [RequestFormLimits(MultipartBodyLengthLimit = MaxStreamedFileSize)]
        [Route("StreamSingleFile")]
        public async Task<ActionResult> UploadStreamSingleFile(CancellationToken cancellationToken)
        {
            IFormFeature formFeature = this.Request.HttpContext.Features.GetRequiredFeature<IFormFeature>();
            var forms = await formFeature.ReadFormAsync(cancellationToken);
            var form = forms.FirstOrDefault();

            Result<string> result = await SaveFile(forms.);

            if (!result.Success)
                return BadRequest(result.Error);

            _logger.LogInformation("Uploaded File: {0}", result.Value);
            return Ok();
        }


        private async Task<Result<string>> SaveFile(IFormFile formFile, CancellationToken cancellationToken = default)
        {
            if (formFile.Length == 0)
                return Result<string>.Fail($"File '{formFile.FileName}' is empty");

            var filePath = Path.GetTempFileName();
            using (var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write))
            {
                await formFile.CopyToAsync(fs, cancellationToken);
            }

            return Result<string>.Ok(filePath);
        }

        private async Task<Result<string>> SaveFile(HttpRequest request, CancellationToken cancellationToken = default)
        {
            if (request.ContentType == null ||
                !request.ContentType.Equals("multipart/form-data", StringComparison.OrdinalIgnoreCase))
                return Result<string>.Fail("Invalid MIME type");

            var filePath = Path.GetTempFileName();
            using (var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write))
            {
                await request.Body.CopyToAsync(fs, cancellationToken);
            }

            return Result<string>.Ok(filePath);
        }

    }
}
