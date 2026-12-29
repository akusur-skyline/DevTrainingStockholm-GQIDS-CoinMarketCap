using System;

using Skyline.AppInstaller;
using Skyline.DataMiner.Automation;
using Skyline.DataMiner.Net.AppPackages;

/// <summary>
/// DataMiner Script Class.
/// </summary>
public class Script
{
    /// <summary>
    /// The script entry point.
    /// </summary>
    /// <param name="engine">Provides access to the Automation engine.</param>
    /// <param name="context">Provides access to the installation context.</param>
    [AutomationEntryPoint(AutomationEntryPointType.Types.InstallAppPackage)]
    public void Install(IEngine engine, AppInstallContext context)
    {
        try
        {
            var installer = new AppInstaller(Engine.SLNetRaw, context);
            installer.InstallDefaultContent();
        }
        catch (ScriptAbortException)
        {
            throw;
        }
        catch (ScriptForceAbortException)
        {
            throw;
        }
        catch (ScriptTimeoutException)
        {
            throw;
        }
        catch (Exception ex)
        {
            engine.Log("Install|Unexpected exception: " + ex);
            engine.ExitFail("CoinMarketCap package installation failed. Check the Automation log.");
        }
    }
}