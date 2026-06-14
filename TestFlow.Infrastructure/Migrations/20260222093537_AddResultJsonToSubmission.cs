using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TestFlow.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddResultJsonToSubmission : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Bazı ortamlarda kolon elle eklenmiş olabiliyor; idempotent çalışsın.
            migrationBuilder.Sql(@"
IF COL_LENGTH('dbo.Submissions', 'ResultJson') IS NULL
BEGIN
    ALTER TABLE [Submissions] ADD [ResultJson] nvarchar(max) NOT NULL DEFAULT N'';
END
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF COL_LENGTH('dbo.Submissions', 'ResultJson') IS NOT NULL
BEGIN
    ALTER TABLE [Submissions] DROP COLUMN [ResultJson];
END
");
        }
    }
}
