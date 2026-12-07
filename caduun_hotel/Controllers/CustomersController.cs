using caduun_hotel.Data;
using caduun_hotel.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace caduun_hotel.Controllers;

[Authorize]
public class CustomersController : Controller
{
    private readonly ApplicationDbContext _context;

    public CustomersController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string? search, bool? vipOnly)
    {
        var query = _context.Customers
            .Include(c => c.Reservations)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(c =>
                c.FullName.ToLower().Contains(term) ||
                c.Phone.ToLower().Contains(term) ||
                (c.Email != null && c.Email.ToLower().Contains(term)) ||
                (c.IdNumber != null && c.IdNumber.ToLower().Contains(term)));
        }

        if (vipOnly == true)
        {
            query = query.Where(c => c.VipStatus);
        }

        ViewBag.Search = search;
        ViewBag.VipOnly = vipOnly;

        var customers = await query.OrderByDescending(c => c.CreatedAt).ToListAsync();
        return View(customers);
    }

    public async Task<IActionResult> Details(int id)
    {
        var customer = await _context.Customers
            .Include(c => c.Reservations.OrderByDescending(r => r.CheckInDate))
                .ThenInclude(r => r.Room)
            .Include(c => c.Reservations)
                .ThenInclude(r => r.Payments)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (customer == null) return NotFound();
        return View(customer);
    }

    public IActionResult Create()
    {
        return View(new Customer());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Customer customer)
    {
        if (!ModelState.IsValid)
        {
            return View(customer);
        }

        customer.CreatedAt = DateTime.UtcNow;
        _context.Customers.Add(customer);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"Guest '{customer.FullName}' registered.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var customer = await _context.Customers.FindAsync(id);
        if (customer == null) return NotFound();
        return View(customer);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Customer customer)
    {
        if (id != customer.Id) return BadRequest();

        var existing = await _context.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        if (existing == null) return NotFound();

        if (!ModelState.IsValid)
        {
            return View(customer);
        }

        customer.CreatedAt = existing.CreatedAt;
        _context.Update(customer);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"Guest '{customer.FullName}' updated.";
        return RedirectToAction(nameof(Details), new { id = customer.Id });
    }

    [Authorize(Roles = "Admin,Manager")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var customer = await _context.Customers.Include(c => c.Reservations).FirstOrDefaultAsync(c => c.Id == id);
        if (customer == null) return NotFound();

        if (customer.Reservations.Any())
        {
            TempData["Error"] = $"Cannot delete '{customer.FullName}' because they have {customer.Reservations.Count} reservation record(s).";
            return RedirectToAction(nameof(Index));
        }

        _context.Customers.Remove(customer);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Guest '{customer.FullName}' deleted.";
        return RedirectToAction(nameof(Index));
    }
}
