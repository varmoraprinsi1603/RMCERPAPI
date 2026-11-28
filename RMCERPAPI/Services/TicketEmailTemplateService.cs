
using Microsoft.AspNetCore.Hosting;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Threading.Tasks;

namespace RMCERPAPI.Services
{
    public class TicketEmailTemplateService
    {
        private readonly IWebHostEnvironment _environment;

        public TicketEmailTemplateService(IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        public async Task<string> BuildTicketEmailBodyAsync(
            Dictionary<string, string> values)
        {
            string templatePath = Path.Combine(
                _environment.ContentRootPath,
                "EmailTemplates",
                "TicketNotification.html"
            );

            string body = await File.ReadAllTextAsync(templatePath);

            foreach (var item in values)
            {
                string value = WebUtility.HtmlEncode(
                    string.IsNullOrWhiteSpace(item.Value) ? "-" : item.Value
                );

                body = body.Replace(
                    "{{" + item.Key + "}}",
                    value
                );
            }

            return body;
        }
    }
}
