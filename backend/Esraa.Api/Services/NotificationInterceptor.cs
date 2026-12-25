using System.Text.RegularExpressions;
using Esraa.Api.Data;
using Esraa.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Esraa.Api.Services;

// Creates notifications in the same SaveChanges call that creates a like / comment / follow / post,
// so no controller needs to change and a notification can never exist without its action.
public class NotificationInterceptor : SaveChangesInterceptor
{
    static readonly Regex Mention = new(@"(?<![\w])@(\w{1,50})", RegexOptions.Compiled);

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData e, InterceptionResult<int> result, CancellationToken ct = default)
    {
        if (e.Context is AppDbContext db) await Collect(db, ct);
        return result;
    }

    static async Task Collect(AppDbContext db, CancellationToken ct)
    {
        var added = db.ChangeTracker.Entries().Where(x => x.State == EntityState.Added).Select(x => x.Entity).ToList();
        var list = new List<Notification>();

        void Add(int to, int from, string type, int? postId, Post? post)
        {
            if (to != 0 && to != from)
                list.Add(new Notification { UserId = to, ActorId = from, Type = type, PostId = postId, Post = post });
        }

        async Task Mentions(string text, int actor, int? postId, Post? post)
        {
            var names = Mention.Matches(text).Select(m => m.Groups[1].Value.ToLower()).Distinct().ToList();
            if (names.Count == 0) return;
            var ids = await db.Users.Where(u => names.Contains(u.Username.ToLower())).Select(u => u.Id).ToListAsync(ct);
            foreach (var id in ids) Add(id, actor, "mention", postId, post);
        }

        foreach (var o in added)
        {
            switch (o)
            {
                case Like l:
                    var owner = await db.Posts.Where(p => p.Id == l.PostId).Select(p => p.UserId).FirstOrDefaultAsync(ct);
                    Add(owner, l.UserId, "like", l.PostId, null);
                    break;
                case Comment c:
                    var postOwner = await db.Posts.Where(p => p.Id == c.PostId).Select(p => p.UserId).FirstOrDefaultAsync(ct);
                    Add(postOwner, c.UserId, "comment", c.PostId, null);
                    await Mentions(c.Content, c.UserId, c.PostId, null);
                    break;
                case Follow f:
                    Add(f.FollowingId, f.FollowerId, "follow", null, null);
                    break;
                case Post p:
                    await Mentions(p.Content, p.UserId, null, p);
                    break;
            }
        }
        if (list.Count > 0) db.Notifications.AddRange(list);
    }
}
