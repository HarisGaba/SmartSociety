using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SmartSociety.Models;

namespace SmartSociety.Data
{
    /// <summary>
    /// Optional DEMO data. Only runs when appsettings.json has "SeedDemoData": true
    /// and the database has no flats yet. Never overwrites real data.
    /// Roles and the admin account are created by DbInitializer, not here.
    /// </summary>
    public static class SeedData
    {
        public static async Task InitializeAsync(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            // Staff accounts are ensured every time (also repairs a wrong role from older versions)
            var guard = await EnsureStaffAsync(userManager, "Arif Khan",
                "guard@smartsociety.com", "Guard@123", "Guard", "0311-9876543");
            var maint = await EnsureStaffAsync(userManager, "Zafar Ahmed",
                "maintenance@smartsociety.com", "Maint@123", "MaintenanceStaff", "0333-5551234");
            var admin = await userManager.FindByEmailAsync("admin@smartsociety.com");

            if (!await context.Flats.AnyAsync())
            {
                await SeedSocietyAsync(context, userManager, guard, maint);
            }

            // Safe to run every time: only adds what is missing (repairs a first run that failed half-way)
            await SeedExtrasAsync(context, userManager, guard, maint, admin);
        }

        private static async Task SeedSocietyAsync(
            ApplicationDbContext context, UserManager<ApplicationUser> userManager,
            ApplicationUser? guard, ApplicationUser? maint)
        {

            // ── Flats ────────────────────────────────────────────────
            var flats = new List<Flat>
            {
                new() { BlockName = "A", FlatNumber = "101", OccupancyType = "Owner"  },
                new() { BlockName = "A", FlatNumber = "102", OccupancyType = "Rented" },
                new() { BlockName = "A", FlatNumber = "103", OccupancyType = "Owner"  },
                new() { BlockName = "B", FlatNumber = "201", OccupancyType = "Rented" },
                new() { BlockName = "B", FlatNumber = "202", OccupancyType = "Owner"  },
                new() { BlockName = "B", FlatNumber = "203", OccupancyType = "Vacant" },
                new() { BlockName = "C", FlatNumber = "301", OccupancyType = "Vacant" },
                new() { BlockName = "C", FlatNumber = "302", OccupancyType = "Vacant" },
            };
            context.Flats.AddRange(flats);
            await context.SaveChangesAsync();

            // ── Residents ────────────────────────────────────────────
            var r1 = await CreateResidentAsync(userManager, context, "Ali Hassan", "ali@resident.com", "0321-1112222", flats[0].FlatId, "Owner");
            var r2 = await CreateResidentAsync(userManager, context, "Sara Malik", "sara@resident.com", "0321-3334444", flats[1].FlatId, "Tenant");
            var r3 = await CreateResidentAsync(userManager, context, "Bilal Sheikh", "bilal@resident.com", "0321-5556666", flats[2].FlatId, "Owner");
            var r4 = await CreateResidentAsync(userManager, context, "Fatima Noor", "fatima@resident.com", "0321-7778888", flats[3].FlatId, "Tenant");
            var r5 = await CreateResidentAsync(userManager, context, "Usman Qureshi", "usman@resident.com", "0321-9990000", flats[4].FlatId, "Owner");
            var residents = new[] { r1, r2, r3, r4, r5 };
            if (residents.Any(r => r == null)) return;

            // ── Bills: 4 months of history (paid) + current month ────
            var bills = new List<MaintenanceBill>();
            var rnd = new Random(42);
            for (int m = 4; m >= 1; m--)
            {
                for (int i = 0; i < 5; i++)
                {
                    decimal water = 600 + rnd.Next(0, 5) * 50;
                    decimal sec = 1200;
                    decimal rep = rnd.Next(0, 3) * 250;
                    bills.Add(NewBill(flats[i], DateTime.Today.AddMonths(-m), water, sec, rep,
                        paid: !(m == 1 && i == 2)));          // one older bill still unpaid
                }
            }
            bills.Add(NewBill(flats[0], DateTime.Today.AddDays(8), 800, 1200, 500, paid: true));
            bills.Add(NewBill(flats[1], DateTime.Today.AddDays(10), 600, 1200, 0, paid: false));
            bills.Add(NewBill(flats[2], DateTime.Today.AddDays(-6), 700, 1200, 800, paid: false)); // overdue
            bills.Add(NewBill(flats[3], DateTime.Today.AddDays(5), 650, 1200, 0, paid: true));
            bills.Add(NewBill(flats[4], DateTime.Today.AddDays(-2), 900, 1200, 1000, paid: false)); // overdue
            context.MaintenanceBills.AddRange(bills);

            // ── Amenities ────────────────────────────────────────────
            var amenities = new List<Amenity>
            {
                new() { Name = "Swimming Pool", Description = "Olympic-size rooftop pool. Open 6am to 10pm daily." },
                new() { Name = "Gym",           Description = "Fully equipped fitness centre with cardio and weights. Open 5am to 11pm." },
                new() { Name = "Clubhouse",     Description = "Community hall for events and gatherings. Capacity 80 persons." },
                new() { Name = "Tennis Court",  Description = "Professional hard court. Book in 1-hour slots." },
                new() { Name = "Prayer Hall",   Description = "Air-conditioned prayer space for all residents. Open 24/7." },
            };
            context.Amenities.AddRange(amenities);
            await context.SaveChangesAsync();

            context.AmenityBookings.AddRange(
                new AmenityBooking { ResidentId = r1!.ResidentId, AmenityId = amenities[1].AmenityId, BookingDate = DateTime.Today.AddDays(1), StartTime = new TimeSpan(7, 0, 0), EndTime = new TimeSpan(8, 0, 0), Status = "Confirmed" },
                new AmenityBooking { ResidentId = r2!.ResidentId, AmenityId = amenities[0].AmenityId, BookingDate = DateTime.Today.AddDays(2), StartTime = new TimeSpan(17, 0, 0), EndTime = new TimeSpan(18, 30, 0), Status = "Confirmed" },
                new AmenityBooking { ResidentId = r3!.ResidentId, AmenityId = amenities[2].AmenityId, BookingDate = DateTime.Today.AddDays(5), StartTime = new TimeSpan(19, 0, 0), EndTime = new TimeSpan(22, 0, 0), Status = "Confirmed" },
                new AmenityBooking { ResidentId = r4!.ResidentId, AmenityId = amenities[3].AmenityId, BookingDate = DateTime.Today.AddDays(-3), StartTime = new TimeSpan(16, 0, 0), EndTime = new TimeSpan(17, 0, 0), Status = "Cancelled" }
            );

            // ── Notices ──────────────────────────────────────────────
            context.Notices.AddRange(
                new Notice { Title = "Water Supply Interruption - Block A", Description = "Water supply to Block A will be interrupted on Sunday from 9am to 1pm for maintenance work. Please store water in advance.", CreatedAt = DateTime.Now.AddDays(-3), IsPublished = true },
                new Notice { Title = "Monthly Meeting - All Residents", Description = "The monthly society meeting will be held on the 25th at 7pm in the Clubhouse. Agenda: budget review, security update and amenity booking policy.", CreatedAt = DateTime.Now.AddDays(-1), IsPublished = true },
                new Notice { Title = "Eid Holiday Schedule", Description = "Society offices will remain closed during the Eid holidays. Emergency contacts stay active. Maintenance requests resume on the 4th.", CreatedAt = DateTime.Now.AddDays(-7), IsPublished = true },
                new Notice { Title = "Draft: Parking Policy Update", Description = "Proposed changes to visitor parking rules. Not yet published.", CreatedAt = DateTime.Now, IsPublished = false }
            );

            // ── Polls (+ votes) ──────────────────────────────────────
            var poll1 = new Poll { Question = "Which new amenity should we add to the society?", Options = "Badminton Court,Children's Play Area,BBQ Area,Rooftop Garden", IsActive = true, CreatedAt = DateTime.Now.AddDays(-5) };
            var poll2 = new Poll { Question = "What time should the main gate close at night?", Options = "10:00 PM,11:00 PM,12:00 AM,Stay open 24/7", IsActive = false, CreatedAt = DateTime.Now.AddDays(-20) };
            context.Polls.AddRange(poll1, poll2);
            await context.SaveChangesAsync();

            context.PollVotes.AddRange(
                new PollVote { PollId = poll1.PollId, ResidentId = r1.ResidentId, SelectedOption = "Badminton Court", VotedAt = DateTime.Now.AddDays(-4) },
                new PollVote { PollId = poll1.PollId, ResidentId = r2.ResidentId, SelectedOption = "Children's Play Area", VotedAt = DateTime.Now.AddDays(-4) },
                new PollVote { PollId = poll1.PollId, ResidentId = r3.ResidentId, SelectedOption = "Badminton Court", VotedAt = DateTime.Now.AddDays(-3) },
                new PollVote { PollId = poll1.PollId, ResidentId = r4.ResidentId, SelectedOption = "Rooftop Garden", VotedAt = DateTime.Now.AddDays(-2) },
                new PollVote { PollId = poll2.PollId, ResidentId = r1.ResidentId, SelectedOption = "11:00 PM", VotedAt = DateTime.Now.AddDays(-19) },
                new PollVote { PollId = poll2.PollId, ResidentId = r5.ResidentId, SelectedOption = "12:00 AM", VotedAt = DateTime.Now.AddDays(-18) }
            );

            // ── Complaints (some assigned to the maintenance account) ─
            context.Complaints.AddRange(
                new Complaint { ResidentId = r1.ResidentId, Category = "Plumbing", Description = "Water is leaking from the bathroom ceiling pipe. It has been dripping for 3 days and is damaging the floor.", Status = "In Progress", AssignedStaffId = maint?.Id, CreatedAt = DateTime.Now.AddDays(-4) },
                new Complaint { ResidentId = r2.ResidentId, Category = "Electrical", Description = "The 2nd floor hallway light has been flickering and went out completely yesterday. Needs urgent replacement.", Status = "Pending", AssignedStaffId = null, CreatedAt = DateTime.Now.AddDays(-2) },
                new Complaint { ResidentId = r3.ResidentId, Category = "Noise", Description = "Loud construction noise starts at 7am every day and continues until 10pm, disturbing daily life.", Status = "Resolved", AssignedStaffId = maint?.Id, CreatedAt = DateTime.Now.AddDays(-10) },
                new Complaint { ResidentId = r4.ResidentId, Category = "Lift", Description = "The Block B lift stops between floors 2 and 3 several times a day.", Status = "Pending", AssignedStaffId = maint?.Id, CreatedAt = DateTime.Now.AddDays(-1) }
            );

            // ── Vehicles ─────────────────────────────────────────────
            context.Vehicles.AddRange(
                new Vehicle { ResidentId = r1.ResidentId, VehicleType = "Car", Make = "Toyota", Model = "Corolla", RegistrationNumber = "KHI-2341", Color = "White" },
                new Vehicle { ResidentId = r3.ResidentId, VehicleType = "Motorcycle", Make = "Honda", Model = "CB150F", RegistrationNumber = "KHI-7892", Color = "Black" },
                new Vehicle { ResidentId = r5.ResidentId, VehicleType = "Car", Make = "Suzuki", Model = "Alto", RegistrationNumber = "LHR-4421", Color = "Silver" }
            );

            // ── Visitors + gate logs ─────────────────────────────────
            var v1 = new Visitor { FlatId = flats[0].FlatId, VisitorName = "Ahmed Raza", Phone = "0312-1234567", VehicleNumber = "KHI-9988", GatePassCode = "A1B2C3D4", ValidFrom = DateTime.Now.AddHours(-2), ValidUntil = DateTime.Now.AddHours(4), IsUsed = true };
            var v2 = new Visitor { FlatId = flats[2].FlatId, VisitorName = "Hina Baig", Phone = "0345-9876543", VehicleNumber = string.Empty, GatePassCode = "E5F6A7B8", ValidFrom = DateTime.Now.AddDays(-1), ValidUntil = DateTime.Now.AddDays(-1).AddHours(3), IsUsed = true };
            var v3 = new Visitor { FlatId = flats[0].FlatId, VisitorName = "Kamran Ali", Phone = "0300-5551212", VehicleNumber = string.Empty, GatePassCode = "C9D0E1F2", ValidFrom = DateTime.Now.AddHours(-1), ValidUntil = DateTime.Now.AddHours(6), IsUsed = false };
            context.Visitors.AddRange(v1, v2, v3);
            await context.SaveChangesAsync();

            await context.SaveChangesAsync();
        }

        // Adds only what is missing, so it is safe to run on every start
        private static async Task SeedExtrasAsync(
            ApplicationDbContext context, UserManager<ApplicationUser> userManager,
            ApplicationUser? guard, ApplicationUser? maint, ApplicationUser? admin)
        {
            if (!await context.EmergencyContacts.AnyAsync())
            {
                context.EmergencyContacts.AddRange(
                    new EmergencyContact { Name = "Police", PhoneNumber = "15", Description = "Emergency police helpline. Available 24/7.", IsActive = true },
                    new EmergencyContact { Name = "Fire Brigade", PhoneNumber = "16", Description = "Fire emergency. Call immediately.", IsActive = true },
                    new EmergencyContact { Name = "Ambulance", PhoneNumber = "1122", Description = "Rescue and ambulance service.", IsActive = true },
                    new EmergencyContact { Name = "Society Security", PhoneNumber = "0300-9990001", Description = "In-house security office. Available 24/7.", IsActive = true },
                    new EmergencyContact { Name = "Gas Emergency", PhoneNumber = "1199", Description = "SSGC gas leak emergency line.", IsActive = true }
                );
            }

            if (!await context.EmergencyAlerts.AnyAsync())
            {
                context.EmergencyAlerts.Add(new EmergencyAlert
                {
                    Title = "Power outage - Block B",
                    Message = "Scheduled power maintenance. Power restored at 4pm.",
                    CreatedAt = DateTime.Now.AddDays(-9),
                    IsActive = false
                });
            }

            if (guard != null && !await context.GateLogs.AnyAsync())
            {
                var v1 = await context.Visitors.FirstOrDefaultAsync(v => v.GatePassCode == "A1B2C3D4");
                var v2 = await context.Visitors.FirstOrDefaultAsync(v => v.GatePassCode == "E5F6A7B8");

                if (v1 != null)
                    context.GateLogs.Add(new GateLog { VisitorId = v1.VisitorId, GuardId = guard.Id, EntryTime = DateTime.Now.AddMinutes(-45), ExitTime = null, Status = "Entered" });
                if (v2 != null)
                    context.GateLogs.Add(new GateLog { VisitorId = v2.VisitorId, GuardId = guard.Id, EntryTime = DateTime.Now.AddDays(-1).AddHours(-1), ExitTime = DateTime.Now.AddDays(-1).AddHours(1), Status = "Exited" });
            }

            if (!await context.Notifications.AnyAsync())
            {
                var ali = await userManager.FindByEmailAsync("ali@resident.com");
                if (ali != null)
                {
                    context.Notifications.AddRange(
                        new Notification { UserId = ali.Id, Title = "New Maintenance Bill", Message = "A bill of Rs. 2,500 was generated.", Icon = "ri-bill-line", IconColor = "text-emerald-600", LinkUrl = "/Resident/MaintenanceBills", CreatedAt = DateTime.Now.AddHours(-5) },
                        new Notification { UserId = ali.Id, Title = "New Notice Posted", Message = "Monthly Meeting - All Residents", Icon = "ri-megaphone-line", IconColor = "text-sky-600", LinkUrl = "/Resident/Notices", CreatedAt = DateTime.Now.AddDays(-1) }
                    );
                }
                if (admin != null)
                {
                    context.Notifications.Add(new Notification { UserId = admin.Id, Title = "New Complaint Filed", Message = "Elevator issue reported in Block B.", Icon = "ri-customer-service-2-line", IconColor = "text-amber-600", LinkUrl = "/Admin/Complaints", CreatedAt = DateTime.Now.AddHours(-3) });
                }
                if (maint != null)
                {
                    context.Notifications.Add(new Notification { UserId = maint.Id, Title = "Complaint Assigned", Message = "Lift problem in Block B has been assigned to you.", Icon = "ri-tools-line", IconColor = "text-emerald-600", LinkUrl = "/Maintenance/Complaints", CreatedAt = DateTime.Now.AddHours(-2) });
                }
            }

            await context.SaveChangesAsync();
        }

        // ── helpers ──────────────────────────────────────────────────
        private static MaintenanceBill NewBill(Flat flat, DateTime due,
            decimal water, decimal security, decimal repair, bool paid) => new()
            {
                FlatId = flat.FlatId,
                DueDate = due.Date,
                WaterCharges = water,
                SecurityCharges = security,
                RepairCharges = repair,
                AmountDue = water + security + repair,
                PaymentStatus = paid ? "Paid" : "Pending"
            };

        private static async Task<ApplicationUser?> EnsureStaffAsync(
            UserManager<ApplicationUser> userManager,
            string fullName, string email, string password, string role, string phone)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new ApplicationUser
                {
                    FullName = fullName,
                    UserName = email,
                    Email = email,
                    PhoneNumber = phone,
                    EmailConfirmed = true
                };
                var result = await userManager.CreateAsync(user, password);
                if (!result.Succeeded) return null;
            }

            // Older versions of this seeder used the role name "Maintenance"
            if (await userManager.IsInRoleAsync(user, "Maintenance"))
                await userManager.RemoveFromRoleAsync(user, "Maintenance");

            if (!await userManager.IsInRoleAsync(user, role))
                await userManager.AddToRoleAsync(user, role);

            return user;
        }

        private static async Task<Resident?> CreateResidentAsync(
            UserManager<ApplicationUser> userManager, ApplicationDbContext context,
            string fullName, string email, string phone, int flatId, string residentType)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new ApplicationUser
                {
                    FullName = fullName,
                    UserName = email,
                    Email = email,
                    PhoneNumber = phone,
                    EmailConfirmed = true
                };
                var result = await userManager.CreateAsync(user, "Resident@123");
                if (!result.Succeeded) return null;
                await userManager.AddToRoleAsync(user, "Resident");
            }

            var existing = await context.Residents.FirstOrDefaultAsync(r => r.UserId == user.Id);
            if (existing != null) return existing;

            var resident = new Resident
            {
                UserId = user.Id,
                FlatId = flatId,
                ResidentType = residentType,
                PhoneNumber = phone
            };
            context.Residents.Add(resident);
            await context.SaveChangesAsync();
            return resident;
        }
    }
}
