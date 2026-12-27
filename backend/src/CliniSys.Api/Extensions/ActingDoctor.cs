using System.Security.Claims;

namespace CliniSys.Api.Extensions;

/// <summary>Reads the doctor a user acts as.</summary>
public static class ActingDoctor
{
    /// <summary>Gets the doctor the user is restricted to.</summary>
    /// <param name="user">Current user.</param>
    /// <param name="doctorId">The user's doctor ID, or <see langword="null"/> for Admin and Staff.</param>
    /// <returns><see langword="false"/> for a doctor account without a linked doctor, which has no access.</returns>
    public static bool TryGetActingDoctorId(this ClaimsPrincipal user, out Guid? doctorId)
    {
        doctorId = null;
        if (user.FindFirstValue("role") != "Doctor") return true;
        if (!Guid.TryParse(user.FindFirstValue("doctorId"), out var id)) return false;
        doctorId = id;
        return true;
    }
}
