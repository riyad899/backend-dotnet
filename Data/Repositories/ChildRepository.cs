using Microsoft.EntityFrameworkCore;
using DotnetServer.Data.Entities;

namespace DotnetServer.Data.Repositories
{
    public interface IChildRepository
    {
        Task<List<Child>> GetByEmployeeIdAsync(int employeeId);
        Task<Child?> GetByIdAsync(int id);
        Task<Child> CreateAsync(Child child);
        Task<Child> UpdateAsync(Child child);
        Task<bool> DeleteAsync(int id);
    }

    public class ChildRepository : IChildRepository
    {
        private readonly ApplicationDbContext _context;

        public ChildRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<Child>> GetByEmployeeIdAsync(int employeeId)
        {
            return await _context.Children
                .Where(c => c.EmployeeId == employeeId)
                .OrderBy(c => c.DateOfBirth)
                .ToListAsync();
        }

        public async Task<Child?> GetByIdAsync(int id)
        {
            return await _context.Children.FindAsync(id);
        }

        public async Task<Child> CreateAsync(Child child)
        {
            _context.Children.Add(child);
            await _context.SaveChangesAsync();
            return child;
        }

        public async Task<Child> UpdateAsync(Child child)
        {
            child.UpdatedAt = DateTime.UtcNow;
            _context.Children.Update(child);
            await _context.SaveChangesAsync();
            return child;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var child = await _context.Children.FindAsync(id);
            if (child == null) return false;

            _context.Children.Remove(child);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
