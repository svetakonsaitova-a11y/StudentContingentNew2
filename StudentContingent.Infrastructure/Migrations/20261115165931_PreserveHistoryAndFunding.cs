using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudentContingent.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PreserveHistoryAndFunding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Старое значение Targeted не задаёт источник финансирования. Не угадываем его при переносе.
            migrationBuilder.Sql(@"IF EXISTS (SELECT 1 FROM [Students] WHERE [FundingBasis] = N'Targeted')
                THROW 51000, N'Есть записи Targeted. Для них требуется явное сопоставление финансирования; см. README.md, раздел переноса старой базы.', 1;
                IF EXISTS (SELECT 1 FROM [Orders] GROUP BY [Number], DATEPART(year,[Date]) HAVING COUNT(*) > 1)
                THROW 51001, N'Устраните повторяющиеся номера приказов в пределах года перед обновлением.', 1;");

            migrationBuilder.DropForeignKey(
                name: "FK_MovementEvents_Students_StudentId",
                table: "MovementEvents");

            migrationBuilder.DropIndex(
                name: "IX_MovementEvents_StudentId",
                table: "MovementEvents");

            migrationBuilder.AddColumn<bool>(
                name: "IsTargeted",
                table: "Students",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastMovementDate",
                table: "Students",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MovementSequence",
                table: "Students",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "NewFundingBasis",
                table: "MovementEvents",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "NewIsTargeted",
                table: "MovementEvents",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PreviousFundingBasis",
                table: "MovementEvents",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "PreviousIsTargeted",
                table: "MovementEvents",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SequenceNumber",
                table: "MovementEvents",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Year",
                table: "Orders",
                type: "int",
                nullable: false,
                computedColumnSql: "DATEPART(year, [Date])",
                stored: true);

            // Нумеруем уже существующие события до создания уникального индекса.
            // Для событий одной даты прежний порядок неизвестен: используем устойчивую сортировку по Id.
            migrationBuilder.Sql(@";WITH numbered AS (
                SELECT [Id], ROW_NUMBER() OVER (PARTITION BY [StudentId] ORDER BY [EffectiveDate], [Id]) AS n
                FROM [MovementEvents])
                UPDATE m SET [SequenceNumber] = n.n FROM [MovementEvents] m JOIN numbered n ON n.[Id] = m.[Id];
                UPDATE s SET [LastMovementDate] = h.lastDate, [MovementSequence] = h.lastNumber
                FROM [Students] s JOIN (
                    SELECT [StudentId], MAX([EffectiveDate]) AS lastDate, MAX([SequenceNumber]) AS lastNumber
                    FROM [MovementEvents] GROUP BY [StudentId]) h ON h.[StudentId] = s.[Id];");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_Number_Year",
                table: "Orders",
                columns: new[] { "Number", "Year" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MovementEvents_StudentId_SequenceNumber",
                table: "MovementEvents",
                columns: new[] { "StudentId", "SequenceNumber" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_MovementEvents_Students_StudentId",
                table: "MovementEvents",
                column: "StudentId",
                principalTable: "Students",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MovementEvents_Students_StudentId",
                table: "MovementEvents");

            migrationBuilder.DropIndex(
                name: "IX_Orders_Number_Year",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_MovementEvents_StudentId_SequenceNumber",
                table: "MovementEvents");

            migrationBuilder.DropColumn(
                name: "Year",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "IsTargeted",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "LastMovementDate",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "MovementSequence",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "NewFundingBasis",
                table: "MovementEvents");

            migrationBuilder.DropColumn(
                name: "NewIsTargeted",
                table: "MovementEvents");

            migrationBuilder.DropColumn(
                name: "PreviousFundingBasis",
                table: "MovementEvents");

            migrationBuilder.DropColumn(
                name: "PreviousIsTargeted",
                table: "MovementEvents");

            migrationBuilder.DropColumn(
                name: "SequenceNumber",
                table: "MovementEvents");

            migrationBuilder.CreateIndex(
                name: "IX_MovementEvents_StudentId",
                table: "MovementEvents",
                column: "StudentId");

            migrationBuilder.AddForeignKey(
                name: "FK_MovementEvents_Students_StudentId",
                table: "MovementEvents",
                column: "StudentId",
                principalTable: "Students",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
