using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Configuration;
using SecureStudentManagement.Models;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
//using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;

namespace SecureStudentManagement.Services
{
    public class CosmosDbService
    {
        private readonly Container _container;

        public CosmosDbService(IConfiguration configuration)
        {
            string connectionString = configuration["CosmosDb:ConnectionString"];
            string databaseName = configuration["CosmosDb:DatabaseName"];
            string containerName = configuration["CosmosDb:ContainerName"];

            CosmosClient client = new CosmosClient(connectionString);
            _container = client.GetContainer(databaseName, containerName);
        }

        // Create a new student record
        public async Task<Student> CreateStudentAsync(Student student)
        {
            if (string.IsNullOrEmpty(student.Id))
            {
                student.Id = Guid.NewGuid().ToString();
            }

            student.CreatedAt = DateTime.UtcNow;
            student.UpdatedAt = DateTime.UtcNow;

            await _container.CreateItemAsync(student, new PartitionKey(student.Id));
            return student;
        }

        // Retrieve student by ID
        public async Task<Student> GetStudentAsync(string id)
        {
            try
            {
                ItemResponse<Student> response = await _container.ReadItemAsync<Student>(
                    id, new PartitionKey(id));
                return response.Resource;
            }
            catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return null;
            }
        }

        // Update existing student
        public async Task<Student> UpdateStudentAsync(Student student)
        {
            student.UpdatedAt = DateTime.UtcNow;

            await _container.UpsertItemAsync(student, new PartitionKey(student.Id));
            return student;
        }

        // Delete student (hard delete)
        public async Task DeleteStudentAsync(string id)
        {
            await _container.DeleteItemAsync<Student>(id, new PartitionKey(id));
        }

        // Soft delete (mark as inactive)
        public async Task<Student> SoftDeleteStudentAsync(string id)
        {
            Student student = await GetStudentAsync(id);
            if (student != null)
            {
                student.EnrolmentStatus = "Inactive";
                student.UpdatedAt = DateTime.UtcNow;

                await _container.UpsertItemAsync(student, new PartitionKey(student.Id));
            }
            return student;
        }

        // Get all students with optional pagination
        public async Task<IEnumerable<Student>> GetStudentsAsync(int pageSize = 10, string continuationToken = null)
        {
            var students = new List<Student>();

            QueryDefinition query = new QueryDefinition("SELECT * FROM c ORDER BY c.lastName, c.firstName");

            QueryRequestOptions options = new QueryRequestOptions
            {
                MaxItemCount = pageSize
            };

            string token = continuationToken;

            using (FeedIterator<Student> resultSet = _container.GetItemQueryIterator<Student>(
                query, token, options))
            {
                while (resultSet.HasMoreResults)
                {
                    FeedResponse<Student> response = await resultSet.ReadNextAsync();
                    students.AddRange(response.ToList());
                    token = response.ContinuationToken;

                    // Only get one page at a time
                    break;
                }
            }

            return students;
        }

        // Search students by name, surname, or ID
        public async Task<IEnumerable<Student>> SearchStudentsAsync(string searchTerm)
        {
            var students = new List<Student>();

            if (string.IsNullOrWhiteSpace(searchTerm))
            {
                return students;
            }

            searchTerm = searchTerm.ToLower();

            // SQL query with OR conditions for different fields
            QueryDefinition query = new QueryDefinition(
                "SELECT * FROM c WHERE CONTAINS(LOWER(c.firstName), @searchTerm) OR " +
                "CONTAINS(LOWER(c.lastName), @searchTerm) OR " +
                "CONTAINS(LOWER(c.id), @searchTerm) OR " +
                "CONTAINS(LOWER(c.email), @searchTerm)")
                .WithParameter("@searchTerm", searchTerm);

            using (FeedIterator<Student> resultSet = _container.GetItemQueryIterator<Student>(query))
            {
                while (resultSet.HasMoreResults)
                {
                    FeedResponse<Student> response = await resultSet.ReadNextAsync();
                    students.AddRange(response.ToList());
                }
            }

            return students;
        }
    }
}