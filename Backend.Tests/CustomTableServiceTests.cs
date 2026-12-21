using Backend.Common;
using Backend.Modules.CustomTable;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Backend.Tests;

public class CustomTableServiceTests
{
    private const int Admin = TasksTestEnv.AdminId, Tam = TasksTestEnv.TamId, WorkerA = TasksTestEnv.WorkerA,
        WorkerB = TasksTestEnv.WorkerB, Visitor = TasksTestEnv.VisitorId, Outsider = TasksTestEnv.Outsider;

    // Task created by WorkerA; WorkerB is a task-scoped Çalışma Yetkisi editor, Outsider has no relation.

    // ---------- Edit permission (EnsureCanEditTask) ----------

    [Fact]
    public async Task AddColumn_AdminTamCreatorAndEditor_Succeed()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env, creatorId: WorkerA, workEditors: [WorkerB]);
        var table = ModuleSeed.Table(env);

        foreach (var user in new[] { Admin, Tam, WorkerA, WorkerB })
        {
            env.As(user);
            Assert.NotNull(await table.AddColumnAsync(task.Id, $"S{user}"));
        }
    }

    [Fact]
    public async Task AddColumn_VisitorAndUnrelatedWorker_AreForbidden()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env, creatorId: WorkerA, workEditors: [WorkerB]);
        var table = ModuleSeed.Table(env);

        env.As(Visitor);
        await Assert.ThrowsAsync<ForbiddenException>(() => table.AddColumnAsync(task.Id, "x"));
        env.As(Outsider);
        await Assert.ThrowsAsync<ForbiddenException>(() => table.AddColumnAsync(task.Id, "x"));
    }

    [Fact]
    public async Task AddColumn_MissingOrDeletedTask_ReturnsNull()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env);
        await ModuleSeed.SoftDeleteTaskAsync(env, task.Id, Admin);
        var table = ModuleSeed.Table(env);

        Assert.Null(await table.AddColumnAsync(999, "x"));
        Assert.Null(await table.AddColumnAsync(task.Id, "x"));
    }

    [Fact]
    public async Task AddColumnAndRow_AssignIncreasingOrder()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env);
        var table = ModuleSeed.Table(env);

        var c1 = await table.AddColumnAsync(task.Id, "A");
        var c2 = await table.AddColumnAsync(task.Id, "B");
        var r1 = await table.AddRowAsync(task.Id);
        var r2 = await table.AddRowAsync(task.Id);

        Assert.Equal([1, 2], new[] { c1!.Order, c2!.Order });
        var response = await table.GetForTaskAsync(task.Id);
        Assert.Equal(["A", "B"], response!.Columns.Select(c => c.Name).ToArray());
        Assert.Equal([r1!.Id, r2!.Id], response.Rows.Select(r => r.Id).ToArray());
    }

    // ---------- Column rename (EnsureCanRenameColumns) ----------

    [Fact]
    public async Task RenameColumn_AdminTamCreatorAndTamGrantEditor_Succeed()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env, creatorId: WorkerA, tamEditors: [WorkerB]);
        var column = await ModuleSeed.Table(env).AddColumnAsync(task.Id, "Eski");
        var table = ModuleSeed.Table(env);

        foreach (var user in new[] { Admin, Tam, WorkerA, WorkerB })
        {
            env.As(user);
            var renamed = await table.RenameColumnAsync(column!.Id, $"Ad{user}");
            Assert.Equal($"Ad{user}", renamed!.Name);
        }
    }

    [Fact]
    public async Task RenameColumn_WorkGrantEditor_IsForbidden_ButCanEditCells()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env, creatorId: WorkerA, workEditors: [WorkerB]);
        var table = ModuleSeed.Table(env);
        var column = await table.AddColumnAsync(task.Id, "Eski");
        var row = await table.AddRowAsync(task.Id);

        env.As(WorkerB);

        await Assert.ThrowsAsync<ForbiddenException>(() => table.RenameColumnAsync(column!.Id, "Yeni"));
        Assert.True(await table.SetCellAsync(row!.Id, column!.Id, "deger"));
        Assert.Equal("Eski", (await env.Context.CustomColumns.FirstAsync(c => c.Id == column.Id)).Name);
    }

    [Fact]
    public async Task RenameColumn_UnknownColumn_ReturnsNull()
    {
        using var env = new TasksTestEnv();

        Assert.Null(await ModuleSeed.Table(env).RenameColumnAsync(999, "x"));
    }

    // ---------- Reading ----------

    [Fact]
    public async Task GetForTask_PrivateTask_ForbiddenForOutsider_AllowedForAssigneeAndAdmin()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env, isPrivate: true, assignees: [WorkerA]);
        var table = ModuleSeed.Table(env);

        env.As(Outsider);
        await Assert.ThrowsAsync<ForbiddenException>(() => table.GetForTaskAsync(task.Id));
        env.As(WorkerA);
        Assert.NotNull(await table.GetForTaskAsync(task.Id));
        env.As(Admin);
        Assert.NotNull(await table.GetForTaskAsync(task.Id));
    }

    [Fact]
    public async Task GetForTask_PublicTask_VisibleToVisitor_MissingTaskReturnsNull()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env);
        var table = ModuleSeed.Table(env);

        env.As(Visitor);

        Assert.NotNull(await table.GetForTaskAsync(task.Id));
        Assert.Null(await table.GetForTaskAsync(999));
    }

    // ---------- Cells ----------

    [Fact]
    public async Task SetCell_CreatesThenUpdates_AndAppearsInTable()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env);
        var table = ModuleSeed.Table(env);
        var column = await table.AddColumnAsync(task.Id, "A");
        var row = await table.AddRowAsync(task.Id);

        Assert.True(await table.SetCellAsync(row!.Id, column!.Id, "bir"));
        Assert.True(await table.SetCellAsync(row.Id, column.Id, "iki"));

        var response = await table.GetForTaskAsync(task.Id);
        Assert.Equal("iki", response!.Rows.Single().Cells[column.Id].Value);
        Assert.Equal(1, await env.Context.CustomCells.CountAsync());
    }

    [Fact]
    public async Task SetCell_Visitor_IsForbidden_UnknownRowReturnsFalse()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env);
        var table = ModuleSeed.Table(env);
        var column = await table.AddColumnAsync(task.Id, "A");
        var row = await table.AddRowAsync(task.Id);

        Assert.False(await table.SetCellAsync(999, column!.Id, "x"));
        env.As(Visitor);
        await Assert.ThrowsAsync<ForbiddenException>(() => table.SetCellAsync(row!.Id, column.Id, "x"));
    }

    [Fact]
    public async Task SetCellColor_Visitor_IsForbidden_AdminSucceeds()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env);
        var table = ModuleSeed.Table(env);
        var column = await table.AddColumnAsync(task.Id, "A");
        var row = await table.AddRowAsync(task.Id);

        Assert.True(await table.SetCellColorAsync(row!.Id, column!.Id, "#ff0000"));
        env.As(Visitor);
        await Assert.ThrowsAsync<ForbiddenException>(() => table.SetCellColorAsync(row.Id, column.Id, "#00ff00"));

        Assert.Equal("#ff0000", (await table.GetForTaskAsync(task.Id) is { } r ? r.Rows.Single().Cells[column.Id].Color : null));
    }

    // ---------- Cell tags ----------

    [Fact]
    public async Task AddCellTag_NormalizesAt_ReusesCaseInsensitively_NoDuplicateOnCell()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env);
        var table = ModuleSeed.Table(env);
        var column = await table.AddColumnAsync(task.Id, "A");
        var row1 = await table.AddRowAsync(task.Id);
        var row2 = await table.AddRowAsync(task.Id);

        var first = await table.AddCellTagAsync(row1!.Id, column!.Id, "  Esra ");
        var again = await table.AddCellTagAsync(row1.Id, column.Id, "@ESRA");
        var other = await table.AddCellTagAsync(row2!.Id, column.Id, "esra");

        Assert.Equal("@Esra", Assert.Single(first!.Tags).Name);
        Assert.Single(again!.Tags);
        Assert.Equal(first.Tags[0].Id, other!.Tags[0].Id);
        Assert.Equal(1, await env.Context.Tags.CountAsync());
        Assert.NotNull(first.Tags[0].Color);
    }

    [Fact]
    public async Task AddCellTag_TurkishCulture_ReusesTagDespiteDotlessI()
    {
        var previous = System.Globalization.CultureInfo.CurrentCulture;
        System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("tr-TR");
        try
        {
            using var env = new TasksTestEnv();
            var task = await ModuleSeed.TaskAsync(env);
            var table = ModuleSeed.Table(env);
            var column = await table.AddColumnAsync(task.Id, "A");
            var row = await table.AddRowAsync(task.Id);

            await table.AddCellTagAsync(row!.Id, column!.Id, "Acil");
            var again = await table.AddCellTagAsync(row.Id, column.Id, "ACIL");

            Assert.Single(again!.Tags);
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public async Task AddCellTag_BlankName_ReturnsNull_AndVisitorIsForbidden()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env);
        var table = ModuleSeed.Table(env);
        var column = await table.AddColumnAsync(task.Id, "A");
        var row = await table.AddRowAsync(task.Id);

        Assert.Null(await table.AddCellTagAsync(row!.Id, column!.Id, "   "));
        env.As(Visitor);
        await Assert.ThrowsAsync<ForbiddenException>(() => table.AddCellTagAsync(row.Id, column.Id, "x"));
        Assert.Equal(0, await env.Context.Tags.CountAsync());
    }

    [Fact]
    public async Task RemoveCellTag_RemovesFromCell_KeepsTagItself()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env);
        var table = ModuleSeed.Table(env);
        var column = await table.AddColumnAsync(task.Id, "A");
        var row = await table.AddRowAsync(task.Id);
        var cell = await table.AddCellTagAsync(row!.Id, column!.Id, "x");

        var result = await table.RemoveCellTagAsync(row.Id, column.Id, cell!.Tags[0].Id);

        Assert.Empty(result!.Tags);
        Assert.Equal(1, await env.Context.Tags.CountAsync());
    }

    // ---------- Soft delete, columns/rows removal ----------

    [Fact]
    public async Task DeleteTable_SoftDeletesColumnsAndRows_HidesThemFromTable()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env);
        var table = ModuleSeed.Table(env);
        await table.AddColumnAsync(task.Id, "A");
        await table.AddRowAsync(task.Id);

        Assert.True(await table.DeleteTableAsync(task.Id));

        var response = await table.GetForTaskAsync(task.Id);
        Assert.Empty(response!.Columns);
        Assert.Empty(response.Rows);
        var deletedRow = await env.Context.CustomRows.SingleAsync();
        var deletedColumn = await env.Context.CustomColumns.SingleAsync();
        Assert.NotNull(deletedRow.DeletedAt);
        Assert.Equal(deletedRow.DeletedAt, deletedColumn.DeletedAt);
    }

    [Fact]
    public async Task DeleteTable_Visitor_IsForbidden_NothingDeleted()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env);
        var table = ModuleSeed.Table(env);
        await table.AddRowAsync(task.Id);

        env.As(Visitor);
        await Assert.ThrowsAsync<ForbiddenException>(() => table.DeleteTableAsync(task.Id));

        Assert.Null((await env.Context.CustomRows.SingleAsync()).DeletedAt);
    }

    [Fact]
    public async Task DeleteRowAndColumn_RemoveThem_ForbiddenForOutsider()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env, creatorId: WorkerA);
        var table = ModuleSeed.Table(env);
        var column = await table.AddColumnAsync(task.Id, "A");
        var row = await table.AddRowAsync(task.Id);

        env.As(Outsider);
        await Assert.ThrowsAsync<ForbiddenException>(() => table.DeleteRowAsync(row!.Id));
        await Assert.ThrowsAsync<ForbiddenException>(() => table.DeleteColumnAsync(column!.Id));

        env.As(WorkerA);
        Assert.True(await table.DeleteRowAsync(row!.Id));
        Assert.True(await table.DeleteColumnAsync(column!.Id));
        Assert.False(await table.DeleteRowAsync(row.Id));
    }

    // ---------- Sub tables ----------

    [Fact]
    public async Task CreateSubTable_IsIdempotent_AndMarksRowHasSubTable()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env);
        var table = ModuleSeed.Table(env);
        var row = await table.AddRowAsync(task.Id);

        await table.CreateSubTableAsync(row!.Id);
        var second = await table.CreateSubTableAsync(row.Id);

        Assert.Single(second!.Columns);
        Assert.Single(second.Rows);
        Assert.True((await table.GetForTaskAsync(task.Id))!.Rows.Single(r => r.Id == row.Id).HasSubTable);
    }

    [Fact]
    public async Task CreateSubTable_Visitor_IsForbidden()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env);
        var table = ModuleSeed.Table(env);
        var row = await table.AddRowAsync(task.Id);

        env.As(Visitor);
        await Assert.ThrowsAsync<ForbiddenException>(() => table.CreateSubTableAsync(row!.Id));
    }

    [Fact]
    public async Task DeleteSubTable_SoftDeletes_SubTableEmptyAfterwards()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env);
        var table = ModuleSeed.Table(env);
        var row = await table.AddRowAsync(task.Id);
        await table.CreateSubTableAsync(row!.Id);

        Assert.True(await table.DeleteSubTableAsync(row.Id));

        var sub = await table.GetSubTableAsync(row.Id);
        Assert.Empty(sub!.Columns);
        Assert.False((await table.GetForTaskAsync(task.Id))!.Rows.Single().HasSubTable);
    }

    // ---------- Reorder ----------

    [Fact]
    public async Task ReorderColumns_AppliesNewOrder_ForbiddenForVisitor()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env);
        var table = ModuleSeed.Table(env);
        var a = await table.AddColumnAsync(task.Id, "A");
        var b = await table.AddColumnAsync(task.Id, "B");

        Assert.True(await table.ReorderColumnsAsync(task.Id, [b!.Id, a!.Id]));
        var response = await table.GetForTaskAsync(task.Id);
        Assert.Equal(["B", "A"], response!.Columns.Select(c => c.Name).ToArray());

        env.As(Visitor);
        await Assert.ThrowsAsync<ForbiddenException>(() => table.ReorderColumnsAsync(task.Id, [a.Id, b.Id]));
    }

    // ---------- Restore (undo) / Import ----------

    [Fact]
    public async Task Restore_ReplacesColumnsAndCells_PreservesRowIdentity_CreatesTags()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env);
        var table = ModuleSeed.Table(env);
        await table.AddColumnAsync(task.Id, "Eski");
        var keptRow = await table.AddRowAsync(task.Id);
        await table.AddRowAsync(task.Id);

        var request = new RestoreTableRequest(
            [new RestoreColumnDto("Yeni1", null), new RestoreColumnDto("Yeni2", "#111111")],
            [
                new RestoreRowDto(keptRow!.Id, [new RestoreCellDto("a", null, ["etiket"]), new RestoreCellDto("b", "#222222", null)], null),
                new RestoreRowDto(null, [new RestoreCellDto("c", null, ["etiket"])], null),
            ]);

        var result = await table.RestoreAsync(task.Id, request);

        Assert.Equal(["Yeni1", "Yeni2"], result!.Columns.Select(c => c.Name).ToArray());
        Assert.Equal(2, result.Rows.Count);
        Assert.Equal(keptRow.Id, result.Rows[0].Id);
        var firstCol = result.Columns[0].Id;
        Assert.Equal("a", result.Rows[0].Cells[firstCol].Value);
        Assert.Equal("@etiket", Assert.Single(result.Rows[0].Cells[firstCol].Tags).Name);
        Assert.Equal(1, await env.Context.Tags.CountAsync());
    }

    [Fact]
    public async Task Restore_Visitor_IsForbidden_UnknownTaskReturnsNull()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env);
        var table = ModuleSeed.Table(env);
        var empty = new RestoreTableRequest([], []);

        Assert.Null(await table.RestoreAsync(999, empty));
        env.As(Visitor);
        await Assert.ThrowsAsync<ForbiddenException>(() => table.RestoreAsync(task.Id, empty));
    }

    [Fact]
    public async Task Import_AdminReplacesTable_OutsiderForbidden()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env, creatorId: WorkerA);
        var table = ModuleSeed.Table(env);
        var request = new ImportTableRequest("dosya.xlsx", [new RestoreColumnDto("K", null)], [new RestoreRowDto(null, [new RestoreCellDto("v", null, null)], null)]);

        env.As(Outsider);
        await Assert.ThrowsAsync<ForbiddenException>(() => table.ImportAsync(task.Id, request.FileName, new RestoreTableRequest(request.Columns, request.Rows)));

        env.As(Admin);
        var result = await table.ImportAsync(task.Id, request.FileName, new RestoreTableRequest(request.Columns, request.Rows));
        Assert.Equal("v", result!.Rows.Single().Cells[result.Columns.Single().Id].Value);
    }

    // ---------- Import size limits ----------

    private static RestoreTableRequest Grid(int columns, int rows, string cellValue = "v") =>
        new(
            Enumerable.Range(0, columns).Select(i => new RestoreColumnDto($"K{i}", null)).ToList(),
            Enumerable.Range(0, rows)
                .Select(_ => new RestoreRowDto(null, Enumerable.Range(0, columns).Select(_ => new RestoreCellDto(cellValue, null, null)).ToList(), null))
                .ToList());

    [Fact]
    public async Task Import_AtTheLimits_Succeeds()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env, creatorId: WorkerA);
        var table = ModuleSeed.Table(env);
        env.As(Admin);

        var result = await table.ImportAsync(task.Id, "sinir.xlsx", Grid(CustomTableService.MaxRestoreColumns, 3, new string('x', CustomTableService.MaxRestoreTextLength)));
        Assert.Equal(CustomTableService.MaxRestoreColumns, result!.Columns.Count);
    }

    [Fact]
    public async Task Import_TooManyRows_IsRejectedAndTableIsUnchanged()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env, creatorId: WorkerA);
        var table = ModuleSeed.Table(env);
        env.As(Admin);
        await table.ImportAsync(task.Id, "ilk.xlsx", Grid(1, 1));

        await Assert.ThrowsAsync<ValidationException>(() => table.ImportAsync(task.Id, "buyuk.xlsx", Grid(1, CustomTableService.MaxRestoreRows + 1)));

        var current = await table.GetForTaskAsync(task.Id);
        Assert.Single(current!.Rows);
    }

    [Fact]
    public async Task Import_TooManyColumns_IsRejected()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env, creatorId: WorkerA);
        var table = ModuleSeed.Table(env);
        env.As(Admin);

        await Assert.ThrowsAsync<ValidationException>(() => table.ImportAsync(task.Id, "genis.xlsx", Grid(CustomTableService.MaxRestoreColumns + 1, 1)));
    }

    [Fact]
    public async Task Import_TooLongCellOrColumnName_IsRejected()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env, creatorId: WorkerA);
        var table = ModuleSeed.Table(env);
        env.As(Admin);
        var tooLong = new string('x', CustomTableService.MaxRestoreTextLength + 1);

        await Assert.ThrowsAsync<ValidationException>(() => table.ImportAsync(task.Id, "uzun.xlsx", Grid(1, 1, tooLong)));
        var longName = new RestoreTableRequest([new RestoreColumnDto(tooLong, null)], []);
        await Assert.ThrowsAsync<ValidationException>(() => table.ImportAsync(task.Id, "uzun.xlsx", longName));
    }

    [Fact]
    public async Task Restore_UndoAlsoHonoursTheLimits()
    {
        using var env = new TasksTestEnv();
        var task = await ModuleSeed.TaskAsync(env, creatorId: WorkerA);
        var table = ModuleSeed.Table(env);
        env.As(Admin);

        await Assert.ThrowsAsync<ValidationException>(() => table.RestoreAsync(task.Id, Grid(1, CustomTableService.MaxRestoreRows + 1)));
    }
}
