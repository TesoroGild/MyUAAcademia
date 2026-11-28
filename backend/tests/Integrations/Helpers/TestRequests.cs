using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using tests.Helpers;

namespace integrations.Helpers
{
    public static class TestRequests
    {
        public static HttpRequestMessage Create(HttpMethod method, string url, string role,
            bool demo = false, string? code = null)
        {
            var req = new HttpRequestMessage(method, url);
            req.Headers.Add(TestAuthHandler.RoleHeader, role);
            if (demo) req.Headers.Add(TestAuthHandler.DemoHeader, "true");
            if (code != null) req.Headers.Add(TestAuthHandler.CodeHeader, code);
            return req;
        }
    }
}
