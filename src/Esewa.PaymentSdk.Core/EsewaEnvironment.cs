namespace Esewa.PaymentSdk.Core;

/// <summary>
/// Supported eSewa environments.
/// </summary>
public enum EsewaEnvironment
{
    /// <summary>
    /// Sandbox (UAT / RC) testing environment using rc-epay gateway.
    /// </summary>
    Sandbox = 0,

    /// <summary>
    /// Alias for Sandbox.
    /// </summary>
    Uat = 0,

    /// <summary>
    /// Live production gateway.
    /// </summary>
    Production = 1
}
