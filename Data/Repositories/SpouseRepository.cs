using Microsoft.EntityFrameworkCore;
using DotnetServer.Data.Entities;

namespace DotnetServer.Data.Repositories
{
    public interface ISpouseRepository
    {
        Task<Spouse?> GetByEmployeeIdAsync(int employeeId);
        Task<Spouse> CreateAsync(Spouse spouse);
        Task<Spouse> UpdateAsync(Spouse spouse);
        Task<bool> DeleteAsync(int employeeId);
    }

    public class SpouseRepository : ISpouseRepository
    {
        private readonly ApplicationDbContext _context;

        public SpouseRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Spouse?> GetByEmployeeIdAsync(int employeeId)
        {
            return await _context.Spouses
                .FirstOrDefaultAsync(s => s.EmployeeId == employeeId);
        }

        public async Task<Spouse> CreateAsync(Spouse spouse)
        {
            _context.Spouses.Add(spouse);
            await _context.SaveChangesAsync();
            return spouse;
        }

        public async Task<Spouse> UpdateAsync(Spouse spouse)
        {
            spouse.UpdatedAt = DateTime.UtcNow;
            _context.Spouses.Update(spouse);
            await _context.SaveChangesAsync();
            return spouse;
        }

        public async Task<bool> DeleteAsync(int employeeId)
        {
            var spouse = await GetByEmployeeIdAsync(employeeId);
            if (spouse == null) return false;

            _context.Spouses.Remove(spouse);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
