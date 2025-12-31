using AzureAppServicePOC.Services;
using Microsoft.AspNetCore.Mvc;

namespace AzureAppServicePOC.Controllers;

[ApiController]
[Route("files")]
public class FilesController : ControllerBase
{
    private readonly IBlobStorageService _blobStorageService;
    private const string ContainerName = "uploads";

    public FilesController(IBlobStorageService blobStorageService)
    {
        _blobStorageService = blobStorageService;
    }

    /// <summary>
    /// Uploads a file to Azure Blob Storage
    /// </summary>
    /// <param name="file">The file to upload</param>
    /// <returns>The SAS URL of the uploaded file (valid for 15 minutes)</returns>
    [HttpPost("upload")]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<string>> UploadFile(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest("No file provided or file is empty.");
        }

        try
        {
            var blobUrl = await _blobStorageService.UploadFileAsync(file, ContainerName);
            return Ok(blobUrl);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Error uploading file: {ex.Message}");
        }
    }
}

