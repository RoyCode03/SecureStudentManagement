using System;
using System.ComponentModel.DataAnnotations;
using Newtonsoft.Json;

namespace SecureStudentManagement.Models
{
    

    public class Student
    {
        [JsonProperty(PropertyName = "id")]
        public string Id { get; set; }

        [JsonProperty(PropertyName = "firstName")]
        [Required(ErrorMessage = "First name is required")]
        [StringLength(50, ErrorMessage = "First name cannot be more than 50 characters")]
        public string FirstName { get; set; }

        [JsonProperty(PropertyName = "lastName")]
        [Required(ErrorMessage = "Last name is required")]
        [StringLength(50, ErrorMessage = "Last name cannot be more than 50 characters")]
        public string LastName { get; set; }

        [JsonProperty(PropertyName = "email")]
        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email address")]
        public string Email { get; set; }

        [JsonProperty(PropertyName = "mobileNumber")]
        [Required(ErrorMessage = "Mobile number is required")]
        [RegularExpression(@"^\d{10}$", ErrorMessage = "Invalid mobile number")]
        public string MobileNumber { get; set; }

        [JsonProperty(PropertyName = "enrolmentStatus")]
        [Required(ErrorMessage = "Enrolment status is required")]
        [RegularExpression("^(Active|Inactive)$", ErrorMessage = "Invalid enrolment status")]
        public string EnrolmentStatus { get; set; } // "Active" or "Inactive"

        [JsonProperty(PropertyName = "profileImageUrl", NullValueHandling = NullValueHandling.Ignore)]
        public string? ProfileImageUrl { get; set; }

        [JsonProperty(PropertyName = "createdAt")]
        public DateTime CreatedAt { get; set; }

        [JsonProperty(PropertyName = "updatedAt")]
        public DateTime UpdatedAt { get; set; }
    }
}