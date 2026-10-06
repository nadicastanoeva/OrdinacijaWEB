using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using OrdinacijaWEB.Models;
using OrdinacijaWEB.Repositories;
using OrdinacijaWEB.Utils;

namespace OrdinacijaWEB.Controllers
{
    [Authorize]
    public class AppointmentsController : Controller
    {
        private readonly IAppointmentRepository _repository;
        private readonly IDoctorWorkingHoursRepository _workingHoursRepository;
        private readonly IMedicalRecordRepository _medicalRecordRepository;

        private readonly IReviewRepository _reviewRepository;

        public AppointmentsController(IAppointmentRepository repository,
            IDoctorWorkingHoursRepository workingHoursRepository,
            IReviewRepository reviewRepository,
            IMedicalRecordRepository medicalRecordRepository)
        {
            _reviewRepository = reviewRepository;
            _repository = repository;
            _workingHoursRepository = workingHoursRepository;
            _medicalRecordRepository = medicalRecordRepository;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                var doctors = await _repository.GetDoctorsAsync();
                var specialties = await _repository.GetSpecialtiesAsync();

                ViewBag.Doctors = doctors?.Select(d => new SelectListItem
                {
                    Value = d.Id.ToString(),
                    Text = !string.IsNullOrEmpty(d.FirstName) ? $"{d.FirstName} {d.LastName}" : d.FullName ?? $"Doctor #{d.Id}"
                }).ToList() ?? new List<SelectListItem>();

                ViewBag.Specialties = specialties?.ToList() ?? new List<string>();

                if (User.IsInRole("Doctor"))
                {
                    var docClaim = User.FindFirst("DoctorId")?.Value;
                    if (int.TryParse(docClaim, out int docId))
                    {
                        ViewBag.CurrentDoctorId = docId;
                    }
                    else
                    {
                        var doctor = DoctorMatcher.FindByUsername(doctors, User.Identity?.Name);
                        if (doctor != null)
                        {
                            ViewBag.CurrentDoctorId = doctor.Id;
                        }
                    }
                }

                if (User.IsInRole("Patient"))
                {
                    var patClaim = User.FindFirst("PatientId")?.Value;
                    if (int.TryParse(patClaim, out int patId))
                    {
                        ViewBag.CurrentPatientId = patId;
                    }
                }
            }
            catch
            {
                ViewBag.Doctors = new List<SelectListItem>();
                ViewBag.Specialties = new List<string>();
            }

            ViewBag.Statuses = new List<string> { "Scheduled", "In Progress", "Completed", "Canceled" };
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetAppointmentsTable(AppointmentFilterModel filter)
        {
            try
            {
                if (filter.PageNumber <= 0) filter.PageNumber = 1;
                if (filter.PageSize <= 0) filter.PageSize = 10;

                if (User.IsInRole("Doctor"))
                {
                    var docClaim = User.FindFirst("DoctorId")?.Value;
                    if (int.TryParse(docClaim, out int docId))
                    {
                        filter.DoctorId = docId;
                    }
                    else
                    {
                        var doctors = await _repository.GetDoctorsAsync();
                        var doctor = DoctorMatcher.FindByUsername(doctors, User.Identity?.Name);
                        if (doctor != null)
                        {
                            filter.DoctorId = doctor.Id;
                        }
                    }
                }

                if (User.IsInRole("Patient"))
                {
                    var patClaim = User.FindFirst("PatientId")?.Value;
                    if (int.TryParse(patClaim, out int patId) && patId > 0)
                    {
                        filter.PatientId = patId;
                    }
                    else
                    {
                        return PartialView("_AppointmentsTablePartial", new PagedResult<AppointmentViewModel>
                        {
                            Items = new List<AppointmentViewModel>(),
                            PageNumber = 1,
                            PageSize = filter.PageSize,
                            TotalCount = 0
                        });
                    }
                }

                var result = await _repository.GetFilteredAppointmentsAsync(filter);

                if (User.IsInRole("Patient") && filter.PatientId.HasValue)
                {
                    ViewBag.ReviewedAppointmentIds = await _reviewRepository.GetReviewedAppointmentIdsAsync(filter.PatientId.Value);
                }

                return PartialView("_AppointmentsTablePartial", result);
            }
            catch
            {
                return StatusCode(500, "Error connecting to API");
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetAppointmentsForExport(AppointmentFilterModel filter)
        {
            try
            {
                if (User.IsInRole("Doctor"))
                {
                    var docClaim = User.FindFirst("DoctorId")?.Value;
                    if (int.TryParse(docClaim, out int docId))
                    {
                        filter.DoctorId = docId;
                    }
                    else
                    {
                        var doctors = await _repository.GetDoctorsAsync();
                        var doctor = DoctorMatcher.FindByUsername(doctors, User.Identity?.Name);
                        if (doctor != null)
                        {
                            filter.DoctorId = doctor.Id;
                        }
                    }
                }

                if (User.IsInRole("Patient"))
                {
                    var patClaim = User.FindFirst("PatientId")?.Value;
                    if (int.TryParse(patClaim, out int patId) && patId > 0)
                    {
                        filter.PatientId = patId;
                    }
                    else
                    {
                        return Json(new List<AppointmentViewModel>());
                    }
                }

                var allAppointments = await _repository.GetAllFilteredAppointmentsAsync(filter);
                return Json(allAppointments);
            }
            catch
            {
                return StatusCode(500, "Error connecting to API");
            }
        }

        [HttpGet]
        public async Task<IActionResult> Create(int? doctorId, DateTime? date, string? time)
        {
            await PopulateDropdownsAsync(0, doctorId ?? 0);
            await LoadLockedPatientAsync();

            var model = new AppointmentCreateViewModel();
            if (doctorId is > 0) model.DoctorId = doctorId.Value;
            if (date.HasValue && date.Value.Date >= DateTime.Today) model.AppointmentDate = date.Value.Date;
            if (TimeSpan.TryParse(time, out var parsedTime)) model.AppointmentTime = parsedTime;

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AppointmentCreateViewModel model)
        {
            if (User.IsInRole("Patient"))
            {
                var patClaim = User.FindFirst("PatientId")?.Value;
                if (int.TryParse(patClaim, out int patId))
                {
                    model.PatientId = patId;
                }
                else
                {
                    ModelState.AddModelError(string.Empty, "Your account is not linked to a patient record.");
                    await PopulateDropdownsAsync(0, model.DoctorId);
                    await LoadLockedPatientAsync();
                    return View(model);
                }
            }

            if (!ModelState.IsValid)
            {
                await PopulateDropdownsAsync(0, model.DoctorId);
                await LoadLockedPatientAsync();
                return View(model);
            }

            model.AppointmentDate = model.AppointmentDate.Date;

            if (model.AppointmentDate < DateTime.Today ||
                (model.AppointmentDate == DateTime.Today && model.AppointmentTime < DateTime.Now.TimeOfDay))
            {
                ModelState.AddModelError(nameof(model.AppointmentDate), "Appointment cannot be scheduled in the past.");
                await PopulateDropdownsAsync(model.PatientId, model.DoctorId);
                await LoadLockedPatientAsync();
                return View(model);
            }

            var hoursError = await ValidateWithinWorkingHoursAsync(model.DoctorId, model.AppointmentDate, model.AppointmentTime);
            if (hoursError != null)
            {
                ModelState.AddModelError(nameof(model.AppointmentTime), hoursError);
                await PopulateDropdownsAsync(model.PatientId, model.DoctorId);
                await LoadLockedPatientAsync();
                return View(model);
            }

            var occupiedTimes = await _repository.GetOccupiedSlotsAsync(model.DoctorId, model.AppointmentDate) ?? new List<string>();
            var requestedTime = model.AppointmentTime.ToString(@"hh\:mm");

            if (occupiedTimes.Contains(requestedTime))
            {
                ModelState.AddModelError(nameof(model.AppointmentTime), "This doctor already has an appointment at this time.");
                await PopulateDropdownsAsync(model.PatientId, model.DoctorId);
                await LoadLockedPatientAsync();
                return View(model);
            }

            bool success = await _repository.CreateAsync(model);
            if (success)
            {
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError("", "Unable to schedule appointment. The doctor or patient may already have an appointment at this time, or an API error occurred.");
            await PopulateDropdownsAsync(model.PatientId, model.DoctorId);

            await LoadLockedPatientAsync();
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            if (id <= 0)
            {
                return RedirectToAction(nameof(Index));
            }

            var appointment = await _repository.GetByIdAsync(id);
            if (appointment == null)
            {
                return NotFound();
            }

            appointment.Id = id;

            if (User.IsInRole("Patient"))
            {
                if (!int.TryParse(User.FindFirst("PatientId")?.Value, out int ownerId) || ownerId <= 0 || appointment.PatientId != ownerId)
                {
                    return Forbid();
                }
            }

            if (User.IsInRole("Patient") && int.TryParse(User.FindFirst("PatientId")?.Value, out int currentPatientId))
            {
                var reviewed = await _reviewRepository.GetReviewedAppointmentIdsAsync(currentPatientId);
                ViewBag.CanReview = appointment.PatientId == currentPatientId
                    && appointment.Status == "Completed"
                    && !reviewed.Contains(appointment.Id);
                ViewBag.AlreadyReviewed = reviewed.Contains(appointment.Id);
            }

            return View(appointment);
        }

        [HttpGet]
        [Authorize(Roles = "Doctor,Administrator")]
        public async Task<IActionResult> Edit(int id)
        {
            if (id <= 0)
            {
                return RedirectToAction(nameof(Index));
            }

            var appointment = await _repository.GetByIdAsync(id);
            if (appointment == null)
            {
                return NotFound();
            }

            appointment.Id = id;
            var model = AppointmentEditViewModel.From(appointment);
            await PopulateEditAsync(model);
            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = "Doctor,Administrator")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AppointmentEditViewModel model)
        {
            if (id <= 0)
            {
                return RedirectToAction(nameof(Index));
            }

            model.Id = id;

            if (!ModelState.IsValid)
            {
                await PopulateEditAsync(model);
                return View(model);
            }

            model.AppointmentDate = model.AppointmentDate.Date;

            var original = await _repository.GetByIdAsync(id);
            bool timeUnchanged = original != null
                && original.DoctorId == model.DoctorId
                && original.AppointmentDate.Date == model.AppointmentDate.Date
                && original.AppointmentTime == model.AppointmentTime;

            bool isOpenStatus = model.Status == "Scheduled" || model.Status == "In Progress";

            if (!timeUnchanged && isOpenStatus &&
                (model.AppointmentDate < DateTime.Today ||
                (model.AppointmentDate == DateTime.Today && model.AppointmentTime < DateTime.Now.TimeOfDay)))
            {
                ModelState.AddModelError(nameof(model.AppointmentDate), "Appointment cannot be scheduled in the past.");
                await PopulateEditAsync(model);
                return View(model);
            }

            if (!timeUnchanged && model.Status != "Canceled")
            {
                var hoursError = await ValidateWithinWorkingHoursAsync(model.DoctorId, model.AppointmentDate, model.AppointmentTime);
                if (hoursError != null)
                {
                    ModelState.AddModelError(nameof(model.AppointmentTime), hoursError);
                    await PopulateEditAsync(model);
                    return View(model);
                }
            }

            if (!timeUnchanged)
            {
                var occupiedTimes = await _repository.GetOccupiedSlotsAsync(model.DoctorId, model.AppointmentDate) ?? new List<string>();
                var requestedTime = model.AppointmentTime.ToString(@"hh\:mm");

                if (occupiedTimes.Contains(requestedTime))
                {
                    ModelState.AddModelError(nameof(model.AppointmentTime), "This doctor already has an appointment at this time.");
                    await PopulateEditAsync(model);
                    return View(model);
                }
            }

            bool wantsFollowUp = model.Status == "Completed" && model.ScheduleFollowUp;
            DateTime followUpDate = default;
            TimeSpan followUpTime = default;

            if (wantsFollowUp)
            {
                if (!model.FollowUpDate.HasValue || !model.FollowUpTime.HasValue)
                {
                    ModelState.AddModelError(nameof(model.FollowUpDate), "Choose a date and a free time slot for the follow-up appointment.");
                    await PopulateEditAsync(model);
                    return View(model);
                }

                followUpDate = model.FollowUpDate.Value.Date;
                followUpTime = model.FollowUpTime.Value;

                if (followUpDate < DateTime.Today ||
                    (followUpDate == DateTime.Today && followUpTime < DateTime.Now.TimeOfDay))
                {
                    ModelState.AddModelError(nameof(model.FollowUpDate), "Follow-up appointment cannot be in the past.");
                    await PopulateEditAsync(model);
                    return View(model);
                }

                var followHoursError = await ValidateWithinWorkingHoursAsync(model.DoctorId, followUpDate, followUpTime);
                if (followHoursError != null)
                {
                    ModelState.AddModelError(nameof(model.FollowUpDate), followHoursError);
                    await PopulateEditAsync(model);
                    return View(model);
                }

                var followOccupied = await _repository.GetOccupiedSlotsAsync(model.DoctorId, followUpDate) ?? new List<string>();
                if (followOccupied.Contains(followUpTime.ToString(@"hh\:mm")))
                {
                    ModelState.AddModelError(nameof(model.FollowUpDate), "That follow-up time slot is already taken.");
                    await PopulateEditAsync(model);
                    return View(model);
                }
            }

            bool success = await _repository.UpdateAsync((AppointmentViewModel)model);
            if (!success)
            {
                ModelState.AddModelError("", "Unable to update appointment. An API error occurred or time slot is taken.");
                await PopulateEditAsync(model);
                return View(model);
            }

            var messages = new List<string> { "Appointment updated." };
            var warnings = new List<string>();

            if (model.Status == "Completed")
            {
                bool hasRecordText = !string.IsNullOrWhiteSpace(model.Anamnesis)
                    || !string.IsNullOrWhiteSpace(model.Diagnosis)
                    || !string.IsNullOrWhiteSpace(model.Therapy);

                if (hasRecordText)
                {
                    var existing = await _medicalRecordRepository.GetByAppointmentIdAsync(id);
                    if (existing == null)
                    {
                        bool saved = await _medicalRecordRepository.AddAsync(new MedicalRecordViewModel
                        {
                            AppointmentId = id,
                            PatientId = model.PatientId,
                            DoctorId = model.DoctorId,
                            Anamnesis = model.Anamnesis?.Trim() ?? string.Empty,
                            Diagnosis = model.Diagnosis?.Trim() ?? string.Empty,
                            Therapy = model.Therapy?.Trim() ?? string.Empty
                        });

                        if (saved) messages.Add("Examination record saved.");
                        else warnings.Add("The examination record could not be saved.");
                    }
                }
            }

            if (wantsFollowUp)
            {
                bool created = await _repository.CreateAsync(new AppointmentCreateViewModel
                {
                    PatientId = model.PatientId,
                    DoctorId = model.DoctorId,
                    AppointmentDate = followUpDate,
                    AppointmentTime = followUpTime,
                    Status = "Scheduled"
                });

                if (created) messages.Add($"Follow-up scheduled for {followUpDate:dd.MM.yyyy} at {followUpTime:hh\\:mm}.");
                else warnings.Add("The follow-up appointment could not be scheduled.");
            }

            TempData["Success"] = string.Join(" ", messages);
            if (warnings.Count > 0) TempData["Error"] = string.Join(" ", warnings);

            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateEditAsync(AppointmentEditViewModel model)
        {
            await PopulateDropdownsAsync(model.PatientId, model.DoctorId);
            ViewBag.ExistingRecord = await _medicalRecordRepository.GetByAppointmentIdAsync(model.Id);
        }

        [HttpPost]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Delete(int id)
        {
            bool success = await _repository.DeleteAsync(id);
            if (success)
            {
                return Json(new { success = true });
            }
            return Json(new { success = false, message = "The appointment could not be deleted. Only canceled or completed appointments can be deleted." });
        }
        [HttpGet]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Deleted()
        {
            var items = await _repository.GetDeletedAsync();
            return View(items);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Restore(int id)
        {
            bool success = await _repository.RestoreAsync(id);

            if (success)
                TempData["Success"] = "Appointment restored successfully.";
            else
                TempData["Error"] = "Error restoring appointment. The time slot may already be taken.";

            return RedirectToAction(nameof(Deleted));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> PermanentDelete(int id)
        {
            bool success = await _repository.PermanentDeleteAsync(id);

            if (success)
                TempData["Success"] = "Appointment permanently deleted.";
            else
                TempData["Error"] = "Error permanently deleting appointment.";

            return RedirectToAction(nameof(Deleted));
        }

        [HttpGet]
        public async Task<IActionResult> SearchPatients(string term)
        {
            var patients = await _repository.GetPatientsAsync();
            if (patients == null)
            {
                return Json(new List<object>());
            }

            if (!string.IsNullOrWhiteSpace(term))
            {
                patients = patients.Where(p =>
                    (!string.IsNullOrEmpty(p.FirstName) && p.FirstName.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(p.LastName) && p.LastName.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(p.EMBG) && p.EMBG.Contains(term))).ToList();
            }

            var result = patients.Select(p => new
            {
                id = p.Id,
                text = $"{p.FirstName} {p.LastName} (EMBG: {p.EMBG})"
            });

            return Json(result);
        }

        private static bool IsWorkingDay(Doctor? doctor, DateTime date)
        {
            var workDaysRaw = string.IsNullOrWhiteSpace(doctor?.WorkDays) ? "1,2,3,4,5" : doctor.WorkDays;
            var workDays = workDaysRaw.Split(',', StringSplitOptions.RemoveEmptyEntries).ToHashSet();

            int isoDay = ((int)date.DayOfWeek == 0) ? 7 : (int)date.DayOfWeek;
            return workDays.Contains(isoDay.ToString());
        }

        private static readonly TimeSpan SlotLength = TimeSpan.FromMinutes(30);

        private async Task<(bool isWorking, TimeSpan start, TimeSpan end)> GetWorkingWindowAsync(Doctor? doctor, int doctorId, DateTime date)
        {
            var (isDayOff, exceptionStart, exceptionEnd) = await GetExceptionForDateAsync(doctorId, date);

            if (isDayOff)
            {
                return (false, TimeSpan.Zero, TimeSpan.Zero);
            }

            if (exceptionStart == null && !IsWorkingDay(doctor, date))
            {
                return (false, TimeSpan.Zero, TimeSpan.Zero);
            }

            var start = exceptionStart ?? doctor?.WorkStartTime ?? new TimeSpan(8, 0, 0);
            var end = exceptionEnd ?? doctor?.WorkEndTime ?? new TimeSpan(16, 0, 0);
            return (true, start, end);
        }

        private async Task<string?> ValidateWithinWorkingHoursAsync(int doctorId, DateTime date, TimeSpan time)
        {
            var doctors = await _repository.GetDoctorsAsync();
            var doctor = doctors?.FirstOrDefault(d => d.Id == doctorId);

            var (isWorking, start, end) = await GetWorkingWindowAsync(doctor, doctorId, date);

            if (!isWorking)
            {
                return "The doctor does not work on the selected date.";
            }

            // Slot mora da zavrsi najkasno na krajot na rabotnoto vreme
            if (time < start || time + SlotLength > end)
            {
                return $"The selected time is outside the doctor's working hours ({start.ToString(@"hh\:mm")} - {end.ToString(@"hh\:mm")}).";
            }

            return null;
        }

        private async Task<(bool isDayOff, TimeSpan? startTime, TimeSpan? endTime)> GetExceptionForDateAsync(int doctorId, DateTime date)
        {
            var exceptions = await _workingHoursRepository.GetByDoctorAndRangeAsync(doctorId, date.Date, date.Date);
            var exception = exceptions?.FirstOrDefault(e => e.WorkDate.Date == date.Date);

            if (exception == null)
            {
                return (false, null, null);
            }

            return (exception.IsDayOff, exception.StartTime, exception.EndTime);
        }

        [HttpGet]
        public async Task<IActionResult> GetAvailableSlots(int doctorId, DateTime date)
        {
            if (date.Date < DateTime.Today)
            {
                return Json(new List<object>());
            }

            var doctors = await _repository.GetDoctorsAsync();
            var doctor = doctors?.FirstOrDefault(d => d.Id == doctorId);

            var (isWorking, startTime, endTime) = await GetWorkingWindowAsync(doctor, doctorId, date);
            if (!isWorking)
            {
                return Json(new List<object>());
            }

            var occupiedTimes = await _repository.GetOccupiedSlotsAsync(doctorId, date) ?? new List<string>();

            var allSlots = new List<object>();
            bool isToday = date.Date == DateTime.Today;
            var now = DateTime.Now.TimeOfDay;

            // Posledniot slot mora da zavrsi vo rabotnoto vreme (pri kraj 17:00 posleden e 16:30)
            for (var time = startTime; time + SlotLength <= endTime; time = time.Add(SlotLength))
            {
                string formattedTime = time.ToString(@"hh\:mm");
                bool isOccupied = occupiedTimes.Contains(formattedTime);
                bool isPast = isToday && time < now;

                allSlots.Add(new
                {
                    time = formattedTime,
                    isAvailable = !isOccupied && !isPast
                });
            }

            return Json(allSlots);
        }

        [Authorize(Roles = "Doctor,Administrator")]
        [HttpPost]
        public async Task<IActionResult> StartExam(int id)
        {
            var appointment = await _repository.GetByIdAsync(id);
            if (appointment == null)
            {
                return Json(new { success = false, message = "Appointment not found." });
            }

            if (appointment.Status != "Scheduled")
            {
                return Json(new { success = false, message = "Only a scheduled appointment can be started." });
            }

            appointment.Id = id;
            appointment.Status = "In Progress";

            bool success = await _repository.UpdateAsync(appointment);
            if (!success)
            {
                return Json(new { success = false, message = "Unable to update appointment status." });
            }

            return Json(new { success = true });
        }

        [Authorize(Roles = "Doctor,Administrator")]
        [HttpPost]
        public async Task<IActionResult> CompleteExam(int id, string notes)
        {
            var appointment = await _repository.GetByIdAsync(id);
            if (appointment == null)
            {
                return Json(new { success = false, message = "Appointment not found." });
            }

            if (appointment.Status != "In Progress")
            {
                return Json(new { success = false, message = "Only an appointment 'In Progress' can be completed." });
            }

            appointment.Id = id;
            appointment.Status = "Completed";
            appointment.Notes = notes;

            bool success = await _repository.UpdateAsync(appointment);
            if (!success)
            {
                return Json(new { success = false, message = "Unable to update appointment status." });
            }

            return Json(new { success = true });
        }

        [Authorize(Roles = "Patient,Administrator")]
        [HttpGet]
        public async Task<IActionResult> FreeSlots()
        {
            var doctors = await _repository.GetDoctorsAsync();
            ViewBag.Doctors = doctors?.Select(d => new SelectListItem
            {
                Value = d.Id.ToString(),
                Text = !string.IsNullOrEmpty(d.FirstName) ? $"{d.FirstName} {d.LastName}" : d.FullName ?? $"Doctor #{d.Id}"
            }).ToList() ?? new List<SelectListItem>();

            var specialties = await _repository.GetSpecialtiesAsync();
            ViewBag.Specialties = specialties?.ToList() ?? new List<string>();

            return View();
        }

        [Authorize(Roles = "Patient,Administrator")]
        [HttpGet]
        public async Task<IActionResult> GetFreeSlots(int doctorId, DateTime date, string? specialty = null)
        {
            if (date.Date < DateTime.Today)
            {
                return Json(new List<object>());
            }

            var doctors = await _repository.GetDoctorsAsync() ?? new List<Doctor>();

            IEnumerable<Doctor> doctorsToSearch = doctors;

            if (doctorId > 0)
            {
                doctorsToSearch = doctorsToSearch.Where(d => d.Id == doctorId);
            }

            if (!string.IsNullOrWhiteSpace(specialty))
            {
                doctorsToSearch = doctorsToSearch.Where(d => string.Equals(d.Specialty, specialty, StringComparison.OrdinalIgnoreCase));
            }

            doctorsToSearch = doctorsToSearch.ToList();

            var interval = TimeSpan.FromMinutes(30);
            bool isToday = date.Date == DateTime.Today;
            var now = DateTime.Now.TimeOfDay;

            var results = new List<object>();

            foreach (var doctor in doctorsToSearch)
            {
                var (isDayOff, exceptionStart, exceptionEnd) = await GetExceptionForDateAsync(doctor.Id, date);

                if (isDayOff)
                {
                    continue;
                }

                if (exceptionStart == null && !IsWorkingDay(doctor, date))
                {
                    continue;
                }

                var occupiedTimes = await _repository.GetOccupiedSlotsAsync(doctor.Id, date) ?? new List<string>();

                var startTime = exceptionStart ?? doctor.WorkStartTime;
                var endTime = exceptionEnd ?? doctor.WorkEndTime;

                for (var time = startTime; time + interval <= endTime; time = time.Add(interval))
                {
                    string formattedTime = time.ToString(@"hh\:mm");
                    bool isPast = isToday && time < now;

                    if (!occupiedTimes.Contains(formattedTime) && !isPast)
                    {
                        results.Add(new
                        {
                            time = formattedTime,
                            doctorId = doctor.Id,
                            doctorName = $"{doctor.FirstName} {doctor.LastName}".Trim(),
                            specialty = doctor.Specialty
                        });
                    }
                }
            }

            var ordered = results
                .OrderBy(r => ((dynamic)r).time)
                .ThenBy(r => ((dynamic)r).doctorName)
                .ToList();

            return Json(ordered);
        }

        private async Task LoadLockedPatientAsync()
        {
            if (!User.IsInRole("Patient")) return;

            if (int.TryParse(User.FindFirst("PatientId")?.Value, out int patId))
            {
                var patients = await _repository.GetPatientsAsync();
                var self = patients?.FirstOrDefault(p => p.Id == patId);
                if (self != null)
                {
                    ViewBag.LockedPatientId = patId;
                    ViewBag.LockedPatient = self;
                }
            }
        }

        private async Task PopulateDropdownsAsync(int selectedPatientId = 0, int selectedDoctorId = 0)
        {
            var doctors = await _repository.GetDoctorsAsync();
            ViewBag.Doctors = doctors?.Select(d => new SelectListItem
            {
                Value = d.Id.ToString(),
                Text = !string.IsNullOrEmpty(d.FirstName) ? $"{d.FirstName} {d.LastName}" : d.FullName ?? $"Doctor #{d.Id}",
                Selected = (d.Id == selectedDoctorId)
            }).ToList() ?? new List<SelectListItem>();

            var patients = await _repository.GetPatientsAsync();

            if (selectedPatientId > 0 && patients != null)
            {
                var patient = patients.FirstOrDefault(p => p.Id == selectedPatientId);
                if (patient != null)
                {
                    ViewBag.SelectedPatientName = $"{patient.FirstName} {patient.LastName} (EMBG: {patient.EMBG})";
                }
            }

            ViewBag.Statuses = new List<string> { "Scheduled", "In Progress", "Completed", "Canceled" };
        }
    }
}