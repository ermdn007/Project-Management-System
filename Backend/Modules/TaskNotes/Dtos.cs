namespace Backend.Modules.TaskNotes;

public record CreateTaskNoteRequest(string Content);

public record UpdateTaskNoteRequest(string Content);

public record AttachmentResponse(
    int Id,
    string FileName,
    string ContentType,
    long SizeBytes,
    DateTime CreatedAt,
    string UploadedByName
);

public record TaskNoteResponse(
    int Id,
    string Content,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    int CreatedByUserId,
    string CreatedByName,
    List<AttachmentResponse> Attachments
);
