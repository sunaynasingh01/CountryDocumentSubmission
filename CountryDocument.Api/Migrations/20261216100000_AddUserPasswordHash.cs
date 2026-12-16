using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
using CountryDocument.Api.Data;
namespace CountryDocument.Api.Migrations;
public partial class AddUserPasswordHash : Migration
{
 protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.AddColumn<string>(name:"PasswordHash",table:"Users",type:"TEXT",nullable:false,defaultValue:"");
 protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropColumn(name:"PasswordHash",table:"Users");
}
