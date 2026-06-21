using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using RisottoDesktop.Modules.Core.Exceptions;
using RisottoDesktop.Modules.Fluent.Services;
using RisottoDesktop.Modules.SqliteAdmin.Services;
using RisottoDesktop.Tests.Helpers;

namespace RisottoDesktop.Tests.Modules.SqliteAdmin.Services;

/// <summary>
/// Tests for the read-only DB inspector. Runs against a real migrated SQLite database (so the
/// notes/jobs tables exist) and focuses on the security guard: ad-hoc queries must reject writes.
/// </summary>
public class SqliteAdminServiceTests : InMemoryDatabaseTestBase
{
    private readonly Mock<IMigrationRunner> _migrationRunner = new();

    private SqliteAdminService CreateSut() =>
        new(ConnectionFactory, _migrationRunner.Object, MockLogger.Object);

    [Fact]
    public async Task ListTables_IncludesMigratedTables_ExcludesSqliteInternal()
    {
        var sut = CreateSut();

        var tables = await sut.ListTablesAsync();

        tables.Should().Contain("notes");
        tables.Should().Contain("jobs");
        tables.Should().NotContain(t => t.StartsWith("sqlite_"));
    }

    [Fact]
    public async Task GetSchema_ReturnsColumns_ForKnownTable()
    {
        var sut = CreateSut();

        var schema = await sut.GetSchemaAsync("notes");

        schema.Columns.Should().Contain(c => c.Name == "id" && c.PrimaryKey > 0);
        schema.Columns.Should().Contain(c => c.Name == "title");
    }

    [Fact]
    public async Task GetSchema_ForUnknownTable_ThrowsTableNotFound()
    {
        var sut = CreateSut();

        var act = () => sut.GetSchemaAsync("no_such_table");

        (await act.Should().ThrowAsync<OperationException>()).Which.Code.Should().Be("SQL_TABLE_NOT_FOUND");
    }

    [Fact]
    public async Task GetRows_CapsAndReportsTotal()
    {
        var sut = CreateSut();

        var result = await sut.GetRowsAsync("notes", limit: 1000, offset: 0);

        result.Table.Should().Be("notes");
        result.Limit.Should().BeLessThanOrEqualTo(500); // hard cap
    }

    [Theory]
    [InlineData("INSERT INTO notes (id) VALUES ('x')")]
    [InlineData("UPDATE notes SET title = 'x'")]
    [InlineData("DELETE FROM notes")]
    [InlineData("DROP TABLE notes")]
    [InlineData("ALTER TABLE notes ADD COLUMN x TEXT")]
    [InlineData("SELECT 1; DROP TABLE notes")] // multi-statement
    [InlineData("ATTACH DATABASE 'x' AS y")]
    public async Task RunQuery_RejectsWrites(string sql)
    {
        var sut = CreateSut();

        var act = () => sut.RunQueryAsync(sql);

        (await act.Should().ThrowAsync<OperationException>()).Which.Code.Should().Be("SQL_WRITE_REJECTED");
    }

    [Fact]
    public async Task RunQuery_AllowsSelect_AndReturnsColumns()
    {
        var sut = CreateSut();

        var result = await sut.RunQueryAsync("SELECT name FROM sqlite_master WHERE type = 'table'");

        result.Columns.Should().Contain("name");
        result.Rows.Should().NotBeEmpty();
    }

    [Fact]
    public async Task RunQuery_AllowsForbiddenWordInsideStringLiteral()
    {
        var sut = CreateSut();

        // "delete" appears only inside a string literal — must NOT be rejected as a write.
        var result = await sut.RunQueryAsync("SELECT 'please delete me' AS msg");

        result.Rows.Should().ContainSingle();
    }
}
