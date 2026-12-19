# Leitstelle Mini

A small simulation of an ambulance dispatch center in Linz. You create emergencies, see how far away each free ambulance is by road, and send one. It then drives along the real streets, and its radio status changes by itself until it is back at its station.

This is a learning project with invented data, not for real use.

## What it does

- **Dispatch:** live map with ambulances, emergencies and distances by road
- **Status codes:** 3 on the way, 4 with the patient, 7 to the hospital, 8 at the hospital, 1 free, 2 at the station
- **Duty roster:** create, read, update and delete shifts
- **Statistics:** missions and response times by priority and by ambulance

## Built with

- .NET 10, ASP.NET Core, Entity Framework Core, SQL Server (LocalDB)
- Angular for the duty roster, plain JavaScript and Leaflet for the map
- FluentValidation, HTTP Basic login, xUnit
- Streets from [OSRM](https://project-osrm.org), map from [OpenStreetMap](https://www.openstreetmap.org/copyright)

## Structure

| Folder | Content |
|---|---|
| `src/Domain` | The rules for ambulances, emergencies and routes |
| `src/Core` | Database, route service, simulation and statistics |
| `src/Web` | API, login and the background worker. `wwwroot` is made by the frontend build, do not edit it |
| `src/Frontend` | All pages: Angular in `src`, plain HTML, CSS and JavaScript in `public` |
| `tests` | Tests for the rules, the services and the whole API |

## Start

You need Windows, the [.NET 10 SDK](https://dotnet.microsoft.com/download) and SQL Server LocalDB.

1. Choose a password and create its hash:

   ```
   cd src/Web
   dotnet run -- hash MyPassword
   ```

2. Copy the result to `PasswordHash` in `src/Web/appsettings.Development.json`. The user name is in the same file.
3. Start the app with `dotnet run` and open http://localhost:5080.

The first start creates the database and fills it with test data.

After a change in `src/Frontend`, run `npm install` (once) and `npm run build` there. This needs Node.js.

Run the tests with `dotnet test` in the main folder. They need LocalDB too.

## Interesting parts

- **Driving on real roads:** [`RouteSplitter`](src/Domain/Routing/RouteSplitter.cs) cuts a road into steps of 150 meters, one for each second.
- **Two dispatchers at the same moment:** a version number makes sure that an ambulance is only sent once. The second request gets `409 Conflict`. See [`SameMomentTests`](tests/Core/SameMomentTests.cs).
- **No internet:** if OSRM does not answer, the ambulances drive in a straight line and the simulation keeps running.
