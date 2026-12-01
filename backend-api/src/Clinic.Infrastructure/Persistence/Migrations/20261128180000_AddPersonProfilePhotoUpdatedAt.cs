using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Clinic.Infrastructure.Persistence;

#nullable disable

namespace Clinic.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ClinicDbContext))]
[Migration("20261128180000_AddPersonProfilePhotoUpdatedAt")]
public partial class AddPersonProfilePhotoUpdatedAt : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "profile_photo_updated_at",
            table: "persons",
            type: "datetimeoffset",
            nullable: true);

        // Every person that already exists has a decided photo state, including a null photo.
        // A null photo from before this column existed cannot be told apart from a deletion.
        // Stamping it stops historical backfill from putting a Core image back.
        // Persons inserted after this migration keep a null timestamp until a photo is supplied or cleared,
        // so the background photo sync can still fill a clinical first sync that omitted photos.
        migrationBuilder.Sql(
            """
            UPDATE [persons]
            SET [profile_photo_updated_at] = COALESCE([last_synced_at], [created_at], SYSDATETIMEOFFSET())
            WHERE [profile_photo_updated_at] IS NULL;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "profile_photo_updated_at",
            table: "persons");
    }
}
