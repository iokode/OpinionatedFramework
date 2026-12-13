using System;
using IOKode.OpinionatedFramework.AspNetCoreIntegrations.Middlewares;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace IOKode.OpinionatedFramework.AspNetCoreIntegrations.OpenApi;

/// <summary>
/// Adds <see cref="OperationRefusedResponseTypesConvention"/> to MVC with the <see cref="OperationRefusedOptions"/> of
/// the application. It is registered with
/// <c>services.ConfigureOptions&lt;OperationRefusedMvcOptionsSetup&gt;()</c>.
/// </summary>
public class OperationRefusedMvcOptionsSetup(IOptions<OperationRefusedOptions> options) : IConfigureOptions<MvcOptions>
{
    /// <exception cref="ArgumentNullException"><paramref name="mvcOptions"/> is <see langword="null"/>.</exception>
    public void Configure(MvcOptions mvcOptions)
    {
        ArgumentNullException.ThrowIfNull(mvcOptions);
        mvcOptions.Conventions.Add(new OperationRefusedResponseTypesConvention(options.Value));
    }
}
