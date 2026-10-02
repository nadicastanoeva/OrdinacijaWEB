using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrdinacijaWEB.Repositories;

namespace OrdinacijaWEB.Controllers
{
    [Authorize]
    public class NotificationsController : Controller
    {
        private readonly INotificationRepository _notificationRepository;

        public NotificationsController(INotificationRepository notificationRepository)
        {
            _notificationRepository = notificationRepository;
        }

        private (int? userId, int? patientId, int? doctorId, string role) GetCurrentIdentity()
        {
            string role = User.IsInRole("Administrator") ? "Administrator"
                        : User.IsInRole("Doctor") ? "Doctor"
                        : User.IsInRole("Patient") ? "Patient"
                        : string.Empty;

            int? userId = int.TryParse(User.FindFirst("UserId")?.Value, out var uid) ? uid : null;
            int? patientId = int.TryParse(User.FindFirst("PatientId")?.Value, out var pid) ? pid : null;
            int? doctorId = int.TryParse(User.FindFirst("DoctorId")?.Value, out var did) ? did : null;

            return (userId, patientId, doctorId, role);
        }

        public async Task<IActionResult> Index(string? typeFilter, string? readFilter)
        {
            var (userId, patientId, doctorId, role) = GetCurrentIdentity();

            var notifications = role switch
            {
                "Administrator" => userId.HasValue ? await _notificationRepository.GetForUserAsync(userId.Value) : new(),
                "Doctor" => doctorId.HasValue ? await _notificationRepository.GetForDoctorAsync(doctorId.Value) : new(),
                "Patient" => patientId.HasValue ? await _notificationRepository.GetForPatientAsync(patientId.Value) : new(),
                _ => new()
            };

            if (!string.IsNullOrEmpty(typeFilter))
            {
                notifications = notifications.Where(n => n.Type == typeFilter).ToList();
            }

            if (readFilter == "unread")
            {
                notifications = notifications.Where(n => !n.IsRead).ToList();
            }
            else if (readFilter == "read")
            {
                notifications = notifications.Where(n => n.IsRead).ToList();
            }

            ViewBag.TypeFilter = typeFilter;
            ViewBag.ReadFilter = readFilter;

            return View(notifications);
        }

        [HttpGet]
        public async Task<IActionResult> Open(int id, string? to)
        {
            await _notificationRepository.MarkAsReadAsync(id);

            if (!string.IsNullOrEmpty(to) && Url.IsLocalUrl(to))
            {
                return LocalRedirect(to);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Recent()
        {
            var (userId, patientId, doctorId, role) = GetCurrentIdentity();

            var notifications = role switch
            {
                "Administrator" => userId.HasValue ? await _notificationRepository.GetForUserAsync(userId.Value) : new(),
                "Doctor" => doctorId.HasValue ? await _notificationRepository.GetForDoctorAsync(doctorId.Value) : new(),
                "Patient" => patientId.HasValue ? await _notificationRepository.GetForPatientAsync(patientId.Value) : new(),
                _ => new()
            };

            var recent = notifications.Take(8).ToList();
            return PartialView("_NotificationsDropdownList", recent);
        }

        [HttpGet]
        public async Task<IActionResult> UnreadCount()
        {
            var (userId, patientId, doctorId, role) = GetCurrentIdentity();

            int count = role switch
            {
                "Administrator" => userId.HasValue ? await _notificationRepository.GetUnreadCountAsync(userId, null, null) : 0,
                "Doctor" => doctorId.HasValue ? await _notificationRepository.GetUnreadCountAsync(null, null, doctorId) : 0,
                "Patient" => patientId.HasValue ? await _notificationRepository.GetUnreadCountAsync(null, patientId, null) : 0,
                _ => 0
            };

            return Json(new { count });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            await _notificationRepository.MarkAsReadAsync(id);
            return Json(new { success = true });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAllAsRead()
        {
            var (userId, patientId, doctorId, role) = GetCurrentIdentity();

            switch (role)
            {
                case "Administrator":
                    await _notificationRepository.MarkAllAsReadAsync(userId, null, null);
                    break;
                case "Doctor":
                    await _notificationRepository.MarkAllAsReadAsync(null, null, doctorId);
                    break;
                case "Patient":
                    await _notificationRepository.MarkAllAsReadAsync(null, patientId, null);
                    break;
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Delete(int id)
        {
            bool success = await _notificationRepository.SoftDeleteAsync(id);

            if (success)
                TempData["Success"] = "Notification deleted.";
            else
                TempData["Error"] = "Error deleting notification.";

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Deleted()
        {
            var notifications = await _notificationRepository.GetDeletedAsync();
            return View(notifications);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Restore(int id)
        {
            bool success = await _notificationRepository.RestoreAsync(id);

            if (success)
                TempData["Success"] = "Notification restored successfully.";
            else
                TempData["Error"] = "Error restoring notification.";

            return RedirectToAction(nameof(Deleted));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> PermanentDelete(int id)
        {
            bool success = await _notificationRepository.PermanentDeleteAsync(id);

            if (success)
                TempData["Success"] = "Notification permanently deleted.";
            else
                TempData["Error"] = "Error permanently deleting notification.";

            return RedirectToAction(nameof(Deleted));
        }
    }
}