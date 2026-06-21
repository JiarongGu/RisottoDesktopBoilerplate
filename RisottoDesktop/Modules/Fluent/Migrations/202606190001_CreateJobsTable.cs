using FluentMigrator;

namespace RisottoDesktop.Modules.Fluent.Migrations;

/// <summary>
/// Creates the jobs table for the durable job queue (see Modules/Jobs).
///
/// Jobs are persisted so long-running work (downloads, AI tasks, future scans) survives
/// pause/close/crash. Container parents roll up their children; checkpoints let an interrupted
/// job resume mid-way. Column naming is snake_case (mapped to PascalCase by Dapper).
/// </summary>
[Migration(202606190001)]
public class CreateJobsTable : Migration
{
    public override void Up()
    {
        Create.Table("jobs")
            .WithColumn("id").AsString().PrimaryKey()
            .WithColumn("type").AsString().NotNullable()
            .WithColumn("title").AsString().Nullable()
            .WithColumn("status").AsString().NotNullable()
            .WithColumn("progress").AsInt32().NotNullable().WithDefaultValue(0)
            .WithColumn("total").AsInt32().NotNullable().WithDefaultValue(0)
            .WithColumn("params").AsString().Nullable()
            .WithColumn("checkpoint").AsString().Nullable()
            .WithColumn("error").AsString().Nullable()
            .WithColumn("result_path").AsString().Nullable()
            .WithColumn("parent_job_id").AsString().Nullable()
            .WithColumn("is_container").AsBoolean().NotNullable().WithDefaultValue(false)
            .WithColumn("origin").AsString().Nullable()
            .WithColumn("created_at").AsString().NotNullable()
            .WithColumn("updated_at").AsString().NotNullable();

        Create.Index("idx_jobs_status").OnTable("jobs").OnColumn("status");
        Create.Index("idx_jobs_parent").OnTable("jobs").OnColumn("parent_job_id");
    }

    public override void Down()
    {
        Delete.Table("jobs");
    }
}
