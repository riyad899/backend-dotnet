using DotnetServer.Modules.Common.Interfaces;
using DotnetServer.Modules.Common.Models;
using DotnetServer.Modules.Employee.Models;
using DotnetServer.Data.Repositories;
using DotnetServer.Data.Entities;
using DotnetServer.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace DotnetServer.Modules.Employee
{
    public class EmployeeModule : IModule
    {
        public IServiceCollection RegisterModule(IServiceCollection services)
        {
            services.AddScoped<IEmployeeRepository, EmployeeRepository>();
            services.AddScoped<ISpouseRepository, SpouseRepository>();
            services.AddScoped<IChildRepository, ChildRepository>();
            return services;
        }

        public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            var employeeGroup = endpoints.MapGroup("/api/employees")
                .WithTags("Employees");

            // Employee endpoints
            employeeGroup.MapGet("/", GetAllEmployees);
            employeeGroup.MapGet("/{id}", GetEmployee);
            employeeGroup.MapPost("/", CreateEmployee);
            employeeGroup.MapPut("/{id}", UpdateEmployee);
            employeeGroup.MapDelete("/{id}", DeleteEmployee);

            // Image upload endpoint
            employeeGroup.MapPost("/upload-image", UploadEmployeeImage)
                .DisableAntiforgery()
                .Accepts<IFormFile>("multipart/form-data");

            // Spouse endpoints
            employeeGroup.MapPost("/{employeeId}/spouse", AddSpouse);
            employeeGroup.MapPut("/{employeeId}/spouse", UpdateSpouse);
            employeeGroup.MapDelete("/{employeeId}/spouse", DeleteSpouse);

            // Children endpoints
            employeeGroup.MapPost("/{employeeId}/children", AddChild);
            employeeGroup.MapPut("/{employeeId}/children/{childId}", UpdateChild);
            employeeGroup.MapDelete("/{employeeId}/children/{childId}", DeleteChild);

            return endpoints;
        }

        // ========== EMPLOYEE ENDPOINTS ==========

        private static async Task<IResult> GetAllEmployees(
            [FromQuery] int page,
            [FromQuery] int pageSize,
            [FromQuery] string? search,
            IEmployeeRepository repository)
        {
            try
            {
                page = page < 1 ? 1 : page;
                pageSize = pageSize < 1 ? 10 : pageSize > 100 ? 100 : pageSize;

                var (employees, total) = await repository.GetAllAsync(page, pageSize, search);

                var employeeDtos = employees.Select(e => new EmployeeDto
                {
                    Id = e.Id,
                    Name = e.Name,
                    NID = e.NID,
                    Email = e.Email,
                    Phone = e.Phone,
                    Department = e.Department,
                    Position = e.Position,
                    DateOfBirth = e.DateOfBirth,
                    JoiningDate = e.JoiningDate,
                    Salary = e.Salary,
                    Address = e.Address,
                    ImageUrl = e.ImageUrl,
                    Spouse = e.Spouse != null ? new SpouseDto
                    {
                        Id = e.Spouse.Id,
                        Name = e.Spouse.Name,
                        NID = e.Spouse.NID,
                        DateOfBirth = e.Spouse.DateOfBirth,
                        Phone = e.Spouse.Phone,
                        Occupation = e.Spouse.Occupation
                    } : null,
                    Children = e.Children.Select(c => new ChildDto
                    {
                        Id = c.Id,
                        Name = c.Name,
                        DateOfBirth = c.DateOfBirth,
                        Gender = c.Gender,
                        Education = c.Education
                    }).ToList()
                }).ToList();

                var response = new PaginatedResponse<EmployeeDto>
                {
                    Data = employeeDtos,
                    Total = total,
                    Page = page,
                    PageSize = pageSize,
                    TotalPages = (int)Math.Ceiling(total / (double)pageSize)
                };

                return Results.Ok(new ApiResponse<PaginatedResponse<EmployeeDto>>
                {
                    Success = true,
                    Message = "Employees retrieved successfully",
                    Data = response
                });
            }
            catch (Exception ex)
            {
                return Results.BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = ex.Message
                });
            }
        }

        private static async Task<IResult> GetEmployee(
            int id,
            IEmployeeRepository repository)
        {
            try
            {
                var employee = await repository.GetByIdAsync(id);
                if (employee == null)
                {
                    return Results.NotFound(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Employee not found"
                    });
                }

                var employeeDto = new EmployeeDto
                {
                    Id = employee.Id,
                    Name = employee.Name,
                    NID = employee.NID,
                    Email = employee.Email,
                    Phone = employee.Phone,
                    Department = employee.Department,
                    Position = employee.Position,
                    DateOfBirth = employee.DateOfBirth,
                    JoiningDate = employee.JoiningDate,
                    Salary = employee.Salary,
                    Address = employee.Address,
                    ImageUrl = employee.ImageUrl,
                    Spouse = employee.Spouse != null ? new SpouseDto
                    {
                        Id = employee.Spouse.Id,
                        Name = employee.Spouse.Name,
                        NID = employee.Spouse.NID,
                        DateOfBirth = employee.Spouse.DateOfBirth,
                        Phone = employee.Spouse.Phone,
                        Occupation = employee.Spouse.Occupation
                    } : null,
                    Children = employee.Children.Select(c => new ChildDto
                    {
                        Id = c.Id,
                        Name = c.Name,
                        DateOfBirth = c.DateOfBirth,
                        Gender = c.Gender,
                        Education = c.Education
                    }).ToList()
                };

                return Results.Ok(new ApiResponse<EmployeeDto>
                {
                    Success = true,
                    Message = "Employee retrieved successfully",
                    Data = employeeDto
                });
            }
            catch (Exception ex)
            {
                return Results.BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = ex.Message
                });
            }
        }

        private static async Task<IResult> CreateEmployee(
            CreateEmployeeRequest request,
            IEmployeeRepository repository,
            HttpContext context)
        {
            try
            {
                // Check authentication
                if (context.Items["Authenticated"] as bool? != true)
                {
                    return Results.Unauthorized();
                }

                // Check admin role
                var userRole = context.Items["UserRole"] as string;
                if (userRole != "admin")
                {
                    return Results.Json(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Only admin users can create employees"
                    }, statusCode: 403);
                }

                // Validate NID uniqueness
                if (await repository.ExistsByNIDAsync(request.NID))
                {
                    return Results.BadRequest(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Employee with this NID already exists"
                    });
                }

                var employee = new Data.Entities.Employee
                {
                    Name = request.Name,
                    NID = request.NID,
                    Email = request.Email,
                    Phone = request.Phone,
                    Department = request.Department,
                    Position = request.Position,
                    DateOfBirth = request.DateOfBirth.HasValue ? DateTime.SpecifyKind(request.DateOfBirth.Value, DateTimeKind.Utc) : (DateTime?)null,
                    JoiningDate = request.JoiningDate.HasValue ? DateTime.SpecifyKind(request.JoiningDate.Value, DateTimeKind.Utc) : (DateTime?)null,
                    Salary = request.Salary,
                    Address = request.Address,
                    ImageUrl = request.ImageUrl,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                await repository.CreateAsync(employee);

                return Results.Ok(new ApiResponse<object>
                {
                    Success = true,
                    Message = "Employee created successfully",
                    Data = new { id = employee.Id }
                });
            }
            catch (Exception ex)
            {
                return Results.BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = ex.Message
                });
            }
        }

        private static async Task<IResult> UpdateEmployee(
            int id,
            UpdateEmployeeRequest request,
            IEmployeeRepository repository,
            HttpContext context)
        {
            try
            {
                // Check authentication
                if (context.Items["Authenticated"] as bool? != true)
                {
                    return Results.Unauthorized();
                }

                // Check admin role
                var userRole = context.Items["UserRole"] as string;
                if (userRole != "admin")
                {
                    return Results.Json(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Only admin users can update employees"
                    }, statusCode: 403);
                }

                var employee = await repository.GetByIdAsync(id);
                if (employee == null)
                {
                    return Results.NotFound(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Employee not found"
                    });
                }

                // Check NID uniqueness if changed
                if (request.NID != null && request.NID != employee.NID)
                {
                    if (await repository.ExistsByNIDAsync(request.NID, id))
                    {
                        return Results.BadRequest(new ApiResponse<object>
                        {
                            Success = false,
                            Message = "Employee with this NID already exists"
                        });
                    }
                    employee.NID = request.NID;
                }

                if (request.Name != null) employee.Name = request.Name;
                if (request.Email != null) employee.Email = request.Email;
                if (request.Phone != null) employee.Phone = request.Phone;
                if (request.Department != null) employee.Department = request.Department;
                if (request.Position != null) employee.Position = request.Position;
                if (request.DateOfBirth.HasValue) employee.DateOfBirth = DateTime.SpecifyKind(request.DateOfBirth.Value, DateTimeKind.Utc);
                if (request.JoiningDate.HasValue) employee.JoiningDate = DateTime.SpecifyKind(request.JoiningDate.Value, DateTimeKind.Utc);
                if (request.Salary.HasValue) employee.Salary = request.Salary;
                if (request.Address != null) employee.Address = request.Address;
                if (request.ImageUrl != null) employee.ImageUrl = request.ImageUrl;

                await repository.UpdateAsync(employee);

                return Results.Ok(new ApiResponse<object>
                {
                    Success = true,
                    Message = "Employee updated successfully"
                });
            }
            catch (Exception ex)
            {
                return Results.BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = ex.Message
                });
            }
        }

        private static async Task<IResult> DeleteEmployee(
            int id,
            IEmployeeRepository repository,
            HttpContext context)
        {
            try
            {
                // Check authentication
                if (context.Items["Authenticated"] as bool? != true)
                {
                    return Results.Unauthorized();
                }

                // Check admin role
                var userRole = context.Items["UserRole"] as string;
                if (userRole != "admin")
                {
                    return Results.Json(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Only admin users can delete employees"
                    }, statusCode: 403);
                }

                var deleted = await repository.DeleteAsync(id);
                if (!deleted)
                {
                    return Results.NotFound(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Employee not found"
                    });
                }

                return Results.Ok(new ApiResponse<object>
                {
                    Success = true,
                    Message = "Employee deleted successfully"
                });
            }
            catch (Exception ex)
            {
                return Results.BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = ex.Message
                });
            }
        }

        // ========== SPOUSE ENDPOINTS ==========

        private static async Task<IResult> AddSpouse(
            int employeeId,
            CreateSpouseRequest request,
            IEmployeeRepository employeeRepository,
            ISpouseRepository spouseRepository,
            HttpContext context)
        {
            try
            {
                // Check authentication
                if (context.Items["Authenticated"] as bool? != true)
                {
                    return Results.Unauthorized();
                }

                // Check admin role
                var userRole = context.Items["UserRole"] as string;
                if (userRole != "admin")
                {
                    return Results.Json(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Only admin users can add spouse information"
                    }, statusCode: 403);
                }

                var employee = await employeeRepository.GetByIdAsync(employeeId);
                if (employee == null)
                {
                    return Results.NotFound(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Employee not found"
                    });
                }

                // Check if spouse already exists
                var existingSpouse = await spouseRepository.GetByEmployeeIdAsync(employeeId);
                if (existingSpouse != null)
                {
                    return Results.BadRequest(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Spouse already exists for this employee"
                    });
                }

                var spouse = new Spouse
                {
                    EmployeeId = employeeId,
                    Name = request.Name,
                    NID = request.NID,
                    DateOfBirth = request.DateOfBirth.HasValue ? DateTime.SpecifyKind(request.DateOfBirth.Value, DateTimeKind.Utc) : (DateTime?)null,
                    Phone = request.Phone,
                    Occupation = request.Occupation
                };

                await spouseRepository.CreateAsync(spouse);

                return Results.Ok(new ApiResponse<object>
                {
                    Success = true,
                    Message = "Spouse added successfully",
                    Data = new { id = spouse.Id }
                });
            }
            catch (Exception ex)
            {
                return Results.BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = ex.Message
                });
            }
        }

        private static async Task<IResult> UpdateSpouse(
            int employeeId,
            CreateSpouseRequest request,
            ISpouseRepository spouseRepository,
            HttpContext context)
        {
            try
            {
                // Check authentication
                if (context.Items["Authenticated"] as bool? != true)
                {
                    return Results.Unauthorized();
                }

                // Check admin role
                var userRole = context.Items["UserRole"] as string;
                if (userRole != "admin")
                {
                    return Results.Json(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Only admin users can update spouse information"
                    }, statusCode: 403);
                }

                var spouse = await spouseRepository.GetByEmployeeIdAsync(employeeId);
                if (spouse == null)
                {
                    return Results.NotFound(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Spouse not found"
                    });
                }

                spouse.Name = request.Name;
                spouse.NID = request.NID;
                spouse.DateOfBirth = request.DateOfBirth.HasValue ? DateTime.SpecifyKind(request.DateOfBirth.Value, DateTimeKind.Utc) : (DateTime?)null;
                spouse.Phone = request.Phone;
                spouse.Occupation = request.Occupation;

                await spouseRepository.UpdateAsync(spouse);

                return Results.Ok(new ApiResponse<object>
                {
                    Success = true,
                    Message = "Spouse updated successfully"
                });
            }
            catch (Exception ex)
            {
                return Results.BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = ex.Message
                });
            }
        }

        private static async Task<IResult> DeleteSpouse(
            int employeeId,
            ISpouseRepository spouseRepository,
            HttpContext context)
        {
            try
            {
                // Check authentication
                if (context.Items["Authenticated"] as bool? != true)
                {
                    return Results.Unauthorized();
                }

                // Check admin role
                var userRole = context.Items["UserRole"] as string;
                if (userRole != "admin")
                {
                    return Results.Json(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Only admin users can delete spouse information"
                    }, statusCode: 403);
                }

                var deleted = await spouseRepository.DeleteAsync(employeeId);
                if (!deleted)
                {
                    return Results.NotFound(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Spouse not found"
                    });
                }

                return Results.Ok(new ApiResponse<object>
                {
                    Success = true,
                    Message = "Spouse deleted successfully"
                });
            }
            catch (Exception ex)
            {
                return Results.BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = ex.Message
                });
            }
        }

        // ========== CHILDREN ENDPOINTS ==========

        private static async Task<IResult> AddChild(
            int employeeId,
            CreateChildRequest request,
            IEmployeeRepository employeeRepository,
            IChildRepository childRepository,
            HttpContext context)
        {
            try
            {
                // Check authentication
                if (context.Items["Authenticated"] as bool? != true)
                {
                    return Results.Unauthorized();
                }

                // Check admin role
                var userRole = context.Items["UserRole"] as string;
                if (userRole != "admin")
                {
                    return Results.Json(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Only admin users can add child information"
                    }, statusCode: 403);
                }

                var employee = await employeeRepository.GetByIdAsync(employeeId);
                if (employee == null)
                {
                    return Results.NotFound(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Employee not found"
                    });
                }

                var child = new Child
                {
                    EmployeeId = employeeId,
                    Name = request.Name,
                    DateOfBirth = request.DateOfBirth.HasValue ? DateTime.SpecifyKind(request.DateOfBirth.Value, DateTimeKind.Utc) : DateTime.UtcNow,
                    Gender = request.Gender,
                    Education = request.Education
                };

                await childRepository.CreateAsync(child);

                return Results.Ok(new ApiResponse<object>
                {
                    Success = true,
                    Message = "Child added successfully",
                    Data = new { id = child.Id }
                });
            }
            catch (Exception ex)
            {
                return Results.BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = ex.Message
                });
            }
        }

        private static async Task<IResult> UpdateChild(
            int employeeId,
            int childId,
            CreateChildRequest request,
            IChildRepository childRepository,
            HttpContext context)
        {
            try
            {
                // Check authentication
                if (context.Items["Authenticated"] as bool? != true)
                {
                    return Results.Unauthorized();
                }

                // Check admin role
                var userRole = context.Items["UserRole"] as string;
                if (userRole != "admin")
                {
                    return Results.Json(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Only admin users can update child information"
                    }, statusCode: 403);
                }

                var child = await childRepository.GetByIdAsync(childId);
                if (child == null || child.EmployeeId != employeeId)
                {
                    return Results.NotFound(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Child not found"
                    });
                }

                child.Name = request.Name;
                child.DateOfBirth = request.DateOfBirth.HasValue ? DateTime.SpecifyKind(request.DateOfBirth.Value, DateTimeKind.Utc) : child.DateOfBirth;
                child.Gender = request.Gender;
                child.Education = request.Education;

                await childRepository.UpdateAsync(child);

                return Results.Ok(new ApiResponse<object>
                {
                    Success = true,
                    Message = "Child updated successfully"
                });
            }
            catch (Exception ex)
            {
                return Results.BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = ex.Message
                });
            }
        }

        private static async Task<IResult> DeleteChild(
            int employeeId,
            int childId,
            IChildRepository childRepository,
            HttpContext context)
        {
            try
            {
                // Check authentication
                if (context.Items["Authenticated"] as bool? != true)
                {
                    return Results.Unauthorized();
                }

                // Check admin role
                var userRole = context.Items["UserRole"] as string;
                if (userRole != "admin")
                {
                    return Results.Json(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Only admin users can delete child information"
                    }, statusCode: 403);
                }

                var child = await childRepository.GetByIdAsync(childId);
                if (child == null || child.EmployeeId != employeeId)
                {
                    return Results.NotFound(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Child not found"
                    });
                }

                await childRepository.DeleteAsync(childId);

                return Results.Ok(new ApiResponse<object>
                {
                    Success = true,
                    Message = "Child deleted successfully"
                });
            }
            catch (Exception ex)
            {
                return Results.BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = ex.Message
                });
            }
        }

        // ========== IMAGE UPLOAD ENDPOINT ==========

        private static async Task<IResult> UploadEmployeeImage(
            HttpContext context,
            IImageUploadService imageUploadService)
        {
            try
            {
                // Check authentication
                if (context.Items["Authenticated"] as bool? != true)
                {
                    return Results.Unauthorized();
                }

                // Check admin role
                var userRole = context.Items["UserRole"] as string;
                if (userRole != "admin")
                {
                    return Results.Json(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Only admin users can upload employee images"
                    }, statusCode: 403);
                }

                // Get the form from the request
                var form = await context.Request.ReadFormAsync();
                var image = form.Files.GetFile("image");

                if (image == null)
                {
                    return Results.BadRequest(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "No image file provided"
                    });
                }

                var imageUrl = await imageUploadService.UploadImageAsync(image);

                return Results.Ok(new ApiResponse<object>
                {
                    Success = true,
                    Message = "Image uploaded successfully",
                    Data = new { imageUrl }
                });
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = ex.Message
                });
            }
            catch (Exception ex)
            {
                return Results.BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = ex.Message
                });
            }
        }
    }
}
