using System.Net;

namespace E_Tax
{
    /// <summary>
    /// Bọc handler của HttpClient cổng thuế: response 401 của mọi request đã đăng nhập (danh sách, chi tiết, tải ZIP)
    /// báo phiên bị cổng từ chối qua <c>onUnauthorized</c>. Đăng nhập và captcha không tính (sai mật khẩu không phải hết phiên).
    /// Callback chạy trên luồng của request, phải an toàn đa luồng. Không ghi URL ra log (URL có thể chứa dữ liệu phiên).
    /// </summary>
    internal sealed class UnauthorizedWatchHandler : DelegatingHandler
    {
        private readonly Action _onUnauthorized;

        public UnauthorizedWatchHandler(HttpMessageHandler inner, Action onUnauthorized) : base(inner)
        {
            _onUnauthorized = onUnauthorized ?? throw new ArgumentNullException(nameof(onUnauthorized));
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (response.StatusCode == HttpStatusCode.Unauthorized && !IsLoginRequest(request.RequestUri))
                _onUnauthorized();
            return response;
        }

        internal static bool IsLoginRequest(Uri? uri)
        {
            if (uri == null) return false;
            string path = uri.IsAbsoluteUri ? uri.AbsolutePath : uri.OriginalString.Split('?')[0];
            return path.EndsWith("security-taxpayer/authenticate", StringComparison.OrdinalIgnoreCase)
                || path.EndsWith("/captcha", StringComparison.OrdinalIgnoreCase)
                || string.Equals(path, "captcha", StringComparison.OrdinalIgnoreCase);
        }
    }
}
