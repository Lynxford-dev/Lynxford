namespace Lynxford.Data;

/// <summary>Tells the save who is signed in. The app implements it; register it with a scoped lifetime.</summary>
/// <typeparam name="TUserId">The user id's type.</typeparam>
public interface ICurrentUserId<TUserId> where TUserId : struct
{
    /// <summary>The signed-in user's id, or null when nobody is (a background job).</summary>
    ValueTask<TUserId?> GetAsync(CancellationToken ct);
}
