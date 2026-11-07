using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using RovensPlaceSystem.Data;

#nullable disable

namespace RovensPlaceSystem.Migrations.Postgres;

[DbContext(typeof(RovensPlacePostgresMigrationsDbContext))]
[Migration("20261107190000_UpdateRoomGuestInformation")]
partial class UpdateRoomGuestInformation
{
}
