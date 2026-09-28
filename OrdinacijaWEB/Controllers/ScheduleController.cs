using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrdinacijaWEB.Models;
using OrdinacijaWEB.Repositories;
using OrdinacijaWEB.Utils;

namespace OrdinacijaWEB.Controllers
{
    [Authorize(Roles = "Doctor,Administrator")]
    public class ScheduleController : Controller
    {
        private static readonly TimeSpan SlotLength = TimeSpan.FromMinutes(30);  

        private readonly IAppointmentRepository _appointments;
        private readonly IDoctorWorkingHoursRepository _workingHours;
        private readonly ILogger<ScheduleController> _logger;

        public ScheduleController(
            IAppointmentRepository appointments,
            IDoctorWorkingHoursRepository workingHours,
            ILogger<ScheduleController> logger)
        {
            _appointments = appointments;
            _workingHours = workingHours;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Index() => RedirectToAction(nameof(Day));

        [HttpGet]
        public async Task<IActionResult> Day(DateTime? date, int? doctorId, CancellationToken ct)
        {
            var day = NormalizeDate(date);
            var model = new DailyScheduleViewModel { Date = day };

            var allDoctors = (await _appointments.GetDoctorsAsync()).ToList();

            if (User.IsInRole("Administrator"))
            {
                model.CanPickDoctor = true;
                model.Doctors = allDoctors
                    .Select(d => new DoctorOption { Id = d.Id, Name = d.FullName, Specialty = d.Specialty })
                    .OrderBy(d => d.Name)
                    .ToList();
            }

            int resolvedId = ResolveDoctorId(allDoctors, doctorId);
            if (resolvedId <= 0)
            {
                model.NoDoctorSelected = true;
                return View(model);
            }

            var doctor = await _appointments.GetDoctorByIdAsync(resolvedId, ct);
            if (doctor == null)
            {
                return NotFound();
            }

            model.DoctorId = doctor.Id;
            model.DoctorName = doctor.FullName;
            model.Specialty = doctor.Specialty;
            model.WorkDays = ParseWorkDays(doctor.WorkDays);

            await ApplyWorkingHoursAsync(model, doctor);

            var appointments = await _appointments.GetDailyScheduleAsync(resolvedId, day, ct);
            BuildTimeline(model, appointments);

            return View(model);
        }

        private static DateTime NormalizeDate(DateTime? date)
        {
            var d = (date ?? DateTime.Today).Date;
            return d.Year is < 2000 or > 2100 ? DateTime.Today : d;
        }

        private int ResolveDoctorId(List<Doctor> doctors, int? requestedId)
        {
            if (User.IsInRole("Doctor"))
            {
                if (int.TryParse(User.FindFirst("DoctorId")?.Value, out int claimId) && claimId > 0)
                    return claimId;

                return DoctorMatcher.FindByUsername(doctors, User.Identity?.Name)?.Id ?? 0;
            }

            if (requestedId is > 0)
                return requestedId.Value;

            return doctors.OrderBy(d => d.FullName).FirstOrDefault()?.Id ?? 0;
        }

        private static HashSet<int> ParseWorkDays(string? raw)
        {
            var source = string.IsNullOrWhiteSpace(raw) ? "1,2,3,4,5" : raw;
            return source.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                         .Select(x => int.TryParse(x, out var n) ? n : 0)
                         .Where(n => n is >= 1 and <= 7)
                         .ToHashSet();
        }

        private async Task ApplyWorkingHoursAsync(DailyScheduleViewModel model, Doctor doctor)
        {
            var exceptions = await _workingHours.GetByDoctorAndRangeAsync(doctor.Id, model.Date, model.Date);
            var exception = exceptions.FirstOrDefault(e => e.WorkDate.Date == model.Date);

            if (exception != null)
            {
                if (exception.IsDayOff)
                {
                    model.IsDayOff = true;
                    model.DayOffReason = "Marked as a day off in working hours.";
                    return;
                }

                if (exception.StartTime != null && exception.EndTime != null)
                {
                    model.WorkStart = exception.StartTime;
                    model.WorkEnd = exception.EndTime;
                    model.HasCustomHours = true;
                    return;
                }
            }

            if (!model.IsWorkDay(model.Date))
            {
                model.IsDayOff = true;
                model.DayOffReason = "This is not one of the doctor's regular working days.";
                return;
            }

            model.WorkStart = doctor.WorkStartTime;
            model.WorkEnd = doctor.WorkEndTime;
        }

        private void BuildTimeline(DailyScheduleViewModel model, List<AppointmentViewModel> all)
        {
            var now = DateTime.Now.TimeOfDay;
            bool isToday = model.IsToday;
            bool isPastDay = model.IsPast;

            var active = all.Where(a => ScheduleSlot.StatusKeyOf(a.Status) != "canceled").ToList();
            model.Canceled = all.Where(a => ScheduleSlot.StatusKeyOf(a.Status) == "canceled")
                                .OrderBy(a => a.AppointmentTime).ToList();

            var grid = new List<TimeSpan>();
            if (!model.IsDayOff && model.WorkStart.HasValue && model.WorkEnd.HasValue)
            {
                for (var t = model.WorkStart.Value; t < model.WorkEnd.Value; t += SlotLength)
                    grid.Add(t);
            }

            var byTime = active.GroupBy(a => a.AppointmentTime)
                               .ToDictionary(g => g.Key, g => g.OrderBy(x => x.Id).ToList());

            var allTimes = grid.Union(byTime.Keys).OrderBy(t => t).ToList();

            foreach (var time in allTimes)
            {
                var end = time + SlotLength;
                bool outside = !grid.Contains(time);
                bool slotPast = isPastDay || (isToday && end <= now);
                bool slotNow = isToday && time <= now && now < end;

                if (byTime.TryGetValue(time, out var list))
                {
                    foreach (var appt in list)
                    {
                        model.Slots.Add(new ScheduleSlot
                        {
                            Start = time,
                            End = end,
                            Appointment = appt,
                            IsPast = slotPast,
                            IsNow = slotNow,
                            IsOutsideHours = outside
                        });
                    }
                }
                else
                {
                    model.Slots.Add(new ScheduleSlot { Start = time, End = end, IsPast = slotPast, IsNow = slotNow });
                }
            }

            model.Total = active.Count;
            model.Completed = active.Count(a => ScheduleSlot.StatusKeyOf(a.Status) == "completed");
            model.InProgress = active.Count(a => ScheduleSlot.StatusKeyOf(a.Status) == "progress");
            model.Upcoming = active.Count(a => ScheduleSlot.StatusKeyOf(a.Status) == "scheduled");
            model.FreeSlots = model.Slots.Count(s => s.IsFree && !s.IsPast);

            model.Current = active.FirstOrDefault(a => ScheduleSlot.StatusKeyOf(a.Status) == "progress");
            model.Next = active
                .Where(a => ScheduleSlot.StatusKeyOf(a.Status) == "scheduled")
                .Where(a => !isToday || a.AppointmentTime + SlotLength > now)
                .Where(a => !isPastDay)
                .OrderBy(a => a.AppointmentTime)
                .FirstOrDefault();
        }
    }
}