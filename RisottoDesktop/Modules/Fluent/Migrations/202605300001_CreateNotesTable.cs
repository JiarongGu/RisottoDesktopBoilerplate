using FluentMigrator;

namespace RisottoDesktop.Modules.Fluent.Migrations;

/// <summary>
/// Creates the notes table for the Note example feature.
///
/// This is the migration pattern: one class per schema change, ordered by the
/// timestamp in the [Migration] attribute (yyyyMMddNNNN). FluentMigrator discovers
/// these by scanning the assembly and applies any that haven't run yet at startup.
/// </summary>
[Migration(202605300001)]
public class CreateNotesTable : Migration
{
    public override void Up()
    {
        Create.Table("notes")
            .WithColumn("id").AsString().PrimaryKey()
            .WithColumn("title").AsString().NotNullable()
            .WithColumn("content").AsString().NotNullable().WithDefaultValue(string.Empty)
            .WithColumn("created_at").AsString().NotNullable()
            .WithColumn("updated_at").AsString().NotNullable();
    }

    public override void Down()
    {
        Delete.Table("notes");
    }
}
