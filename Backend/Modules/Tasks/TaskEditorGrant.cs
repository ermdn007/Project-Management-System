using Backend.Modules.Auth;

namespace Backend.Modules.Tasks;

// Records which level a "Yetkilendir" editor was granted, specific to one task — kept
// separate from the user's global Role so the grant never touches (or is touched by)
// their account-wide permission level. Only Role.TamYetki or Role.CalismaYetkisi are
// valid values here; enforced by the service layer, not the database.
public class TaskEditorGrant
{
    public int Id { get; set; }
    public int TaskItemId { get; set; }
    public TaskItem? TaskItem { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public Role Role { get; set; }
}
