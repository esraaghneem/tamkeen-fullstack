namespace Esraa.Api.Entities;

// Types: like, comment, follow, mention
public class Notification
{
    public int Id { get; set; }
    public int UserId { get; set; }          // recipient
    public User User { get; set; } = null!;
    public int ActorId { get; set; }         // who did it
    public User Actor { get; set; } = null!;
    public string Type { get; set; } = "";
    public int? PostId { get; set; }
    public Post? Post { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
