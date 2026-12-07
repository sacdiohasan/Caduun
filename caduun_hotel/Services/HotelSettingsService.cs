using caduun_hotel.Data;
using caduun_hotel.Models;
using Microsoft.EntityFrameworkCore;

namespace caduun_hotel.Services;

public class HotelSettingsService
{
    private readonly ApplicationDbContext _context;

    public HotelSettingsService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<HotelSetting> GetSettingsAsync()
    {
        return await _context.HotelSettings.AsNoTracking().FirstOrDefaultAsync()
               ?? new HotelSetting();
    }
}
