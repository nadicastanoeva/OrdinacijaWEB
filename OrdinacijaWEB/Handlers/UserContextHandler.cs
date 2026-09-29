namespace OrdinacijaWEB.Handlers
{
    public class UserContextHandler : DelegatingHandler
    {
        private readonly IHttpContextAccessor _accessor;

        public UserContextHandler(IHttpContextAccessor accessor) => _accessor = accessor;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var user = _accessor.HttpContext?.User;
            if (user?.Identity?.IsAuthenticated == true)
            {
                request.Headers.Remove("X-User-Id");
                request.Headers.Remove("X-User-Name");
                request.Headers.Remove("X-User-Role");

                var id = user.FindFirst("UserId")?.Value;
                var name = user.Identity.Name;
                var role = user.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;

                if (!string.IsNullOrEmpty(id)) request.Headers.TryAddWithoutValidation("X-User-Id", id);
                if (!string.IsNullOrEmpty(name)) request.Headers.TryAddWithoutValidation("X-User-Name", Uri.EscapeDataString(name));
                if (!string.IsNullOrEmpty(role)) request.Headers.TryAddWithoutValidation("X-User-Role", role);
            }
            return base.SendAsync(request, ct);
        }
    }
}