using OrdinacijaWEB.Models;

namespace OrdinacijaWEB.Utils
{
    public static class DoctorMatcher
    {
        public static Doctor? FindByUsername(IEnumerable<Doctor>? doctors, string? username)
        {
            if (doctors == null || string.IsNullOrWhiteSpace(username))
            {
                return null;
            }

            string NormalizeName(string s) =>
                new string(s.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();

            var normalizedUsername = NormalizeName(username);
            if (normalizedUsername.Length == 0)
            {
                return null;
            }

            var doctorList = doctors.ToList();

            
            var exact = doctorList.FirstOrDefault(d =>
                string.Equals($"{d.FirstName} {d.LastName}", username, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(d.FullName, username, StringComparison.OrdinalIgnoreCase));
            if (exact != null)
            {
                return exact;
            }

            
            var normalizedMatch = doctorList.FirstOrDefault(d =>
                NormalizeName($"{d.FirstName}{d.LastName}") == normalizedUsername);
            if (normalizedMatch != null)
            {
                return normalizedMatch;
            }

            
            var initialLastNameMatch = doctorList.FirstOrDefault(d =>
            {
                if (string.IsNullOrEmpty(d.FirstName) || string.IsNullOrEmpty(d.LastName))
                {
                    return false;
                }

                var candidate = NormalizeName($"{d.FirstName[0]}{d.LastName}");
                return candidate == normalizedUsername;
            });
            if (initialLastNameMatch != null)
            {
                return initialLastNameMatch;
            }

            
            var containsMatch = doctorList.FirstOrDefault(d =>
            {
                if (string.IsNullOrEmpty(d.FirstName) || string.IsNullOrEmpty(d.LastName))
                {
                    return false;
                }

                var first = NormalizeName(d.FirstName);
                var last = NormalizeName(d.LastName);
                return normalizedUsername.Contains(first) && normalizedUsername.Contains(last);
            });
            if (containsMatch != null)
            {
                return containsMatch;
            }

            
            var lastNameMatches = doctorList.Where(d =>
                !string.IsNullOrEmpty(d.LastName) &&
                normalizedUsername.Contains(NormalizeName(d.LastName))).ToList();

            return lastNameMatches.Count == 1 ? lastNameMatches[0] : null;
        }
    }
}