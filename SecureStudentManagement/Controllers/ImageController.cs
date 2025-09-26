using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SecureStudentManagement.Services;
using System.Threading.Tasks;

namespace SecureStudentManagement.Controllers
{
    [Authorize(Policy = "AdminOnly")]
    public class ImageController : Controller
    {
        private readonly BlobStorageService _blobStorageService;

        public ImageController(BlobStorageService blobStorageService)
        {
            _blobStorageService = blobStorageService;
        }

        // Get secure image URL
        [HttpGet]
        public IActionResult GetSecureImageUrl(string studentId, string extension = null)
        {
            string imageUrl = _blobStorageService.GetImageUrl(studentId, extension);

            if (string.IsNullOrEmpty(imageUrl))
            {
                return NotFound();
            }

            return Json(new { url = imageUrl });
        }

        // Upload image endpoint (could be used for AJAX uploads)
        [HttpPost]
        public async Task<IActionResult> UploadImage(IFormFile file, string studentId)
        {
            if (file == null || string.IsNullOrEmpty(studentId))
            {
                return BadRequest("File and student ID are required");
            }

            try
            {
                string imageUrl = await _blobStorageService.UploadImageAsync(file, studentId);
                return Json(new { success = true, url = imageUrl });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        // Delete image endpoint
        [HttpPost]
        public async Task<IActionResult> DeleteImage(string studentId)
        {
            if (string.IsNullOrEmpty(studentId))
            {
                return BadRequest("Student ID is required");
            }

            await _blobStorageService.DeleteImageAsync(studentId);
            return Json(new { success = true });
        }
    }
}
