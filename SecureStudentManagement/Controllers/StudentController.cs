using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SecureStudentManagement.Models;
using SecureStudentManagement.Services;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SecureStudentManagement.Controllers
{
    [Authorize(Policy = "AdminOnly")]
    public class StudentController : Controller
    {
        private readonly CosmosDbService _cosmosDbService;
        private readonly BlobStorageService _blobStorageService; // We'll implement this in the next section
        private readonly ILogger<StudentController> _logger;

        public StudentController(CosmosDbService cosmosDbService, BlobStorageService blobStorageService, ILogger<StudentController> logger)
        {
            _cosmosDbService = cosmosDbService;
            _blobStorageService = blobStorageService;
            _logger = logger;
        }

        // Show student list with pagination

        public async Task<IActionResult> Index(int page = 1, int pageSize = 10, string continuationToken = null)
        {
            var students = await _cosmosDbService.GetStudentsAsync(pageSize, continuationToken);
            return View(students);
        }

        // Search students
        [HttpGet]
        public async Task<IActionResult> Search(string searchTerm)
        {
            if (string.IsNullOrEmpty(searchTerm))
            {
                return RedirectToAction("Index");
            }

            var students = await _cosmosDbService.SearchStudentsAsync(searchTerm);
            return View("Index", students);
        }

        // Show form to create a new student
        public IActionResult Create()
        {
            return View();
        }

        // Process the creation of a new student
        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> Create(Student student, IFormFile profileImage)
        //{
        //    if (ModelState.IsValid)
        //    {
        //        // Handle profile image upload (we'll implement this in the next section)
        //        if (profileImage != null)
        //        {
        //            string imageUrl = await _blobStorageService.UploadImageAsync(profileImage, student.Id);
        //            student.ProfileImageUrl = imageUrl;
        //        }

        //        await _cosmosDbService.CreateStudentAsync(student);
        //        return RedirectToAction("Index");
        //    }

        //    return View(student);
        //}

        // Process the creation of a new student
        // Process the creation of a new student
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Student student, IFormFile profileImage)
        {
            _logger.LogInformation("Create action started");

            if (ModelState.IsValid)
            {
                _logger.LogInformation("Model state is valid");

                try
                {
                    // Generate a unique Id for the student
                    student.Id = Guid.NewGuid().ToString();

                    // Set CreatedAt and UpdatedAt
                    student.CreatedAt = DateTime.Now;
                    student.UpdatedAt = DateTime.Now;

                    // Handle profile image upload
                    if (profileImage != null)
                    {
                        string imageUrl = await _blobStorageService.UploadImageAsync(profileImage, student.Id);
                        student.ProfileImageUrl = imageUrl;
                    }

                    // Create the student document
                    await _cosmosDbService.CreateStudentAsync(student);

                    _logger.LogInformation("Student created successfully");

                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "An error occurred while creating the student record");
                }
            }
            else
            {
                _logger.LogInformation("Model state is not valid");

                foreach (var error in ModelState.Values.SelectMany(v => v.Errors))
                {
                    _logger.LogInformation($"Error: {error.ErrorMessage}");
                }
            }

            return View(student);
        }





        // Show details of a specific student
        public async Task<IActionResult> Details(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }

            Student student = await _cosmosDbService.GetStudentAsync(id);
            if (student == null)
            {
                return NotFound();
            }

            return View(student);
        }

        // Show form to edit a student
        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }

            Student student = await _cosmosDbService.GetStudentAsync(id);
            if (student == null)
            {
                return NotFound();
            }

            return View(student);
        }

        // Process the update of a student
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, Student student, IFormFile profileImage)
        {
            if (id != student.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                // Handle profile image update
                if (profileImage != null)
                {
                    string imageUrl = await _blobStorageService.UploadImageAsync(profileImage, student.Id);
                    student.ProfileImageUrl = imageUrl;
                }

                await _cosmosDbService.UpdateStudentAsync(student);
                return RedirectToAction("Index");
            }

            return View(student);
        }

        // Show confirmation page for deletion
        public async Task<IActionResult> Delete(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }

            Student student = await _cosmosDbService.GetStudentAsync(id);
            if (student == null)
            {
                return NotFound();
            }

            return View(student);
        }

        // Process the deletion of a student
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id, bool permanentDelete = false)
        {
            if (permanentDelete)
            {
                // Hard delete - delete from Cosmos DB and remove image from Blob Storage
                await _cosmosDbService.DeleteStudentAsync(id);
                await _blobStorageService.DeleteImageAsync(id);
            }
            else
            {
                // Soft delete - just mark as inactive
                await _cosmosDbService.SoftDeleteStudentAsync(id);
            }

            return RedirectToAction("Index");
        }
    }
}