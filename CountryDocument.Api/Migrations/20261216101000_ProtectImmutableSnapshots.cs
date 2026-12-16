using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using CountryDocument.Api.Data;
namespace CountryDocument.Api.Migrations;
public partial class ProtectImmutableSnapshots : Migration
{
 protected override void Up(MigrationBuilder migrationBuilder)
 {
  migrationBuilder.Sql("CREATE TRIGGER IF NOT EXISTS TR_DocumentSnapShots_NoUpdate BEFORE UPDATE ON DocumentSnapShots BEGIN SELECT RAISE(ABORT, 'Document snapshots are immutable'); END;");
  migrationBuilder.Sql("CREATE TRIGGER IF NOT EXISTS TR_DocumentSnapShots_NoDelete BEFORE DELETE ON DocumentSnapShots BEGIN SELECT RAISE(ABORT, 'Document snapshots are immutable'); END;");
 }
 protected override void Down(MigrationBuilder migrationBuilder)
 {
  migrationBuilder.Sql("DROP TRIGGER IF EXISTS TR_DocumentSnapShots_NoUpdate;");
  migrationBuilder.Sql("DROP TRIGGER IF EXISTS TR_DocumentSnapShots_NoDelete;");
 }
}
