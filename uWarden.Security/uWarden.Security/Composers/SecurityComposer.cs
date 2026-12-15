using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Web.Common.ApplicationBuilder;
using uWarden.Security.Middlewares;

namespace uWarden.Security.Composers
{
    public class SecurityComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.Configure<SecurityMiddlewareOptions>(builder.Config.GetSection("Umbraco:Security"));

            builder.Services.Configure<UmbracoPipelineOptions>(options =>
            {
                options.AddFilter(new UmbracoPipelineFilter(nameof(SecurityMiddleware),
                        prePipeline: app =>
                        {
                            app.UseMiddleware<SecurityMiddleware>();
                        }));
            });
        }
    }
}
