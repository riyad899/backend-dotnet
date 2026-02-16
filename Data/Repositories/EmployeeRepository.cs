using Microsoft.EntityFrameworkCore;
using DotnetServer.Data.Entities;

namespace DotnetServer.Data.Repositories
{
    public interface IEmployeeRepository
    {
        Task<(List<Employee> employees, int total)> GetAllAsync(int page, int pageSize, string? search);
        Task<Employee?> GetByIdAsync(int id);
        Task<Employee> CreateAsync(Employee employee);
        Task<Employee> UpdateAsync(Employee employee);
        Task<bool> DeleteAsync(int id);
        Task<bool> ExistsByNIDAsync(string nid, int? excludeId = null);
    }

    public class EmployeeRepository : IEmployeeRepository
    {
        private readonly ApplicationDbContext _context;

        public EmployeeRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<(List<Employee> employees, int total)> GetAllAsync(int page, int pageSize, string? search)
        {
            var query = _context.Employees
                .Include(e => e.Spouse)
                .Include(e => e.Children)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.ToLower();
                query = query.Where(e =>
                    e.Name.ToLower().Contains(search) ||
                    e.NID.ToLower().Contains(search) ||
                    (e.Department != null && e.Department.ToLower().Contains(search)) ||
                    (e.Email != null && e.Email.ToLower().Contains(search))
                );
            }

            var total = await query.CountAsync();
            var employees = await query
                .OrderByDescending(e => e.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (employees, total);
        }

        public async Task<Employee?> GetByIdAsync(int id)
        {
            return await _context.Employees
                .Include(e => e.Spouse)
                .Include(e => e.Children)
                .FirstOrDefaultAsync(e => e.Id == id);
        }

        public async Task<Employee> CreateAsync(Employee employee)
        {
            _context.Employees.Add(employee);
            await _context.SaveChangesAsync();
            return employee;
        }

        public async Task<Employee> UpdateAsync(Employee employee)
        {
            employee.UpdatedAt = DateTime.UtcNow;
            _context.Employees.Update(employee);
            await _context.SaveChangesAsync();
            return employee;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var employee = await _context.Employees.FindAsync(id);
            if (employee == null) return false;

            _context.Employees.Remove(employee);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> ExistsByNIDAsync(string nid, int? excludeId = null)
        {
            var query = _context.Employees.Where(e => e.NID == nid);
            if (excludeId.HasValue)
            {
                query = query.Where(e => e.Id != excludeId.Value);
            }
            return await query.AnyAsync();
        }
    }
}
