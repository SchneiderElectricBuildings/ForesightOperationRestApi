# Demo Database

The examples and the Postman demo run against any Foresight Operation server. You supply the target
object with `--path` or `--id`, and the quickstart and explore examples need no specific objects at
all.

This folder adds a small example **building** so you have realistic, full assets to point at, and so
the Postman demo runs out of the box. It is modeled on how the EcoStruxure Building global demo
structures its assets, but it is purpose-built for the starter pack and is **not a copy of any
production or marketing demo database**. The values are plausible but invented.

Import creates four asset groups and one program under `/Server 1/REST API Examples`.

Table – What the import creates

| Object | What it is |
| --- | --- |
| `AHU-1` | A full air handling unit. The examples suggest targets in it. |
| `Energy Meters` | Eight utility and energy meters, modeled as consumption monitors. |
| `IoT Sensors` | Wireless environmental sensors across two zones. |
| `Site Summary` | Building and energy KPIs. |
| `Simulation` | A Script program that drives the points, so the demo is live as soon as it is imported. |

## AHU-1, the air handling unit

One air handling unit under `/Server 1/REST API Examples/AHU-1`, organized the way a real unit is,
across the analog, binary, integer, and string data types.

Table – Sensors (`AHU-1/Sensors`)

| Point | Type | Unit |
| --- | --- | --- |
| Supply Air Temperature | Analog (AV) | deg C |
| Return Air Temperature | Analog (AV) | deg C |
| Outdoor Air Temperature | Analog (AV) | deg C |
| Mixed Air Temperature | Analog (AV) | deg C |
| Supply Air Humidity | Analog (AV) | percent |
| Return Air Humidity | Analog (AV) | percent |
| Supply Air Pressure | Analog (AV) | Pa |
| Supply Air Flow | Analog (AV) | m3/h |
| CO2 Level | Analog (AV) | ppm |
| Filter Differential Pressure | Analog (AV) | Pa |
| Supply Fan Status | Binary (BV) | 0 stopped, 1 running |
| Filter Status | Binary (BV) | 0 clean, 1 dirty |

Table – Setpoints (`AHU-1/Setpoints`)

| Point | Type | Unit |
| --- | --- | --- |
| Supply Air Temperature Setpoint | Analog (AV) | deg C |
| Supply Air Pressure Setpoint | Analog (AV) | Pa |
| CO2 Setpoint | Analog (AV) | ppm |
| Occupied Temperature Setpoint | Analog (AV) | deg C |

Table – Commands (`AHU-1/Commands`)

| Point | Type | Unit |
| --- | --- | --- |
| Supply Fan Speed Command | Analog (AV) | percent |
| Return Fan Speed Command | Analog (AV) | percent |
| Heating Valve Command | Analog (AV) | percent |
| Cooling Valve Command | Analog (AV) | percent |
| Outdoor Air Damper Command | Analog (AV) | percent |
| Supply Fan Start Stop | Binary (BV) | 0 stop, 1 start |
| Heating Enable | Binary (BV) | 0 off, 1 on |
| Cooling Enable | Binary (BV) | 0 off, 1 on |

Table – Status (`AHU-1/Status`)

| Point | Type | Values |
| --- | --- | --- |
| Occupancy Mode | Integer (IV) | 0 unoccupied, 1 occupied, 2 standby |
| Unit Mode | Integer (IV) | 0 off, 1 heating, 2 cooling, 3 economizer |
| Unit Status | String (SV) | free text |
| In Alarm | Binary (BV) | 0 normal, 1 in alarm |

Table – Trends and alarms

| Object | Type | Watches |
| --- | --- | --- |
| `AHU-1/Trends/Supply Air Temperature Trend` | Change-of-value trend log | Sensors/Supply Air Temperature, logged on a change of 0.5 |
| `AHU-1/Trends/Supply Fan Speed Trend` | Change-of-value trend log | Commands/Supply Fan Speed Command, logged on a change of 0.5 |
| `AHU-1/Alarms/High Supply Air Temperature` | Out of range alarm | Sensors/Supply Air Temperature, above 25 or below 5, after 15 seconds |
| `AHU-1/Alarms/Dirty Filter` | Change of state alarm | Sensors/Filter Status, in alarm at 1 |
| `AHU-1/Alarms/Supply Fan Failure` | Change of state alarm | Sensors/Supply Fan Status, in alarm at 0 for 15 seconds, shunted while the fan is commanded off |

The trend logs and alarms import already bound to their points.

Foresight Operation has no simple multistate server point, so **Occupancy Mode** and **Unit Mode**
are integer values, which cover the multistate case for the examples.

## Energy Meters

Eight meters under `/Server 1/REST API Examples/Energy Meters`, as `meter.MeterObject` (shown as
Consumption Monitor in WorkStation), the way the global demo models metering. Each imports with its
update rate, log interval, and range set, and bound to its counter.

| Meter | Measures |
| --- | --- |
| Main Incomer | Whole-building electrical energy, kWh |
| HVAC | HVAC electrical energy, kWh |
| Lighting | Lighting electrical energy, kWh |
| Small Power | Small power and receptacle energy, kWh |
| Solar PV | Rooftop solar generation, kWh |
| EV Charging | Electric vehicle charging energy, kWh |
| Water | Domestic water, cubic meters |
| Gas | Natural gas, cubic meters |

A consumption monitor reads a running total, the way a real meter reports kWh, and works out the
hourly, daily, and monthly consumption itself. The simulation program keeps one counter per meter,
so every meter accumulates from the moment of import, and each can also be read as a trend log.
The counters and their bindings are listed in `simulation/SIMULATION.md`.

## IoT Sensors

Wireless environmental sensors under `/Server 1/REST API Examples/IoT Sensors`, in two zones
(`Zone 1`, `Zone 2`). Each zone has the same set, so the group is a good target for the children and
batch-read examples.

| Point | Type | Unit |
| --- | --- | --- |
| Temperature | Analog (AV) | deg C |
| Humidity | Analog (AV) | percent |
| CO2 | Analog (AV) | ppm |
| Illuminance | Analog (AV) | lux |
| Sound Level | Analog (AV) | dBA |
| PM2.5 | Analog (AV) | ug/m3 |
| Occupancy | Binary (BV) | 0 vacant, 1 occupied |
| Battery Level | Analog (AV) | percent |

In production these values usually arrive through an IoT interface over MQTT. The demo represents the
resulting points, so you do not need a broker to run the examples against them.

## Site Summary

Building and energy KPIs under `/Server 1/REST API Examples/Site Summary`.

| Point | Type | Unit |
| --- | --- | --- |
| Total Electrical Load kW | Analog (AV) | kW |
| Total Utility kW | Analog (AV) | kW |
| Renewable Generation kW | Analog (AV) | kW |
| Energy Use Intensity | Analog (AV) | kWh/m2/year |
| Carbon Intensity | Analog (AV) | gCO2/kWh |
| Average Space Temperature | Analog (AV) | deg C |
| Average Space Humidity | Analog (AV) | percent |
| Occupied Zones | Integer (IV) | count |

Under `Site Summary/Loads` are seven instantaneous load and flow points, which the simulation
program totals into the meter counters. They are HVAC kW, Lighting kW, Small Power kW,
EV Charging kW, Solar kW, Water Flow, and Gas Flow.

## Import it

1. In Foresight WorkStation, select `/Server 1` in the System Tree.
2. Choose **Import** and select `foresight-rest-api-demo.xml` from this folder.
3. Confirm the import. The **REST API Examples** folder, with **AHU-1**, **Energy Meters**,
   **IoT Sensors**, **Site Summary**, and the **Simulation** program under it, appears under
   `/Server 1`.

Nothing else needs to be configured. The program is compiled and bound, the trend logs and alarms
are bound, and the meters start to accumulate. Every point and meter is ready to read, force, and
subscribe to immediately. The setpoints accept writes, and so do the Supply Fan Speed Command, Supply
Fan Start Stop, Heating Enable and Cooling Enable commands. The sensors and the commands the
Simulation program computes, being the return fan speed, the two valves and the damper, refuse a write
with 262147 "Read only property", and accept a force.

The file was exported from Foresight Operation build 8.0.1.20.

**Importing it again.** Importing the file a second time onto a server that already has the folder
does not create a second copy. It updates the existing objects in place and writes the setpoints and
commands back to the values in the file. The meters keep their totals.

## The demo is live

The **Simulation** program drives the points from time of day, an occupancy schedule, and the
setpoints, so values change, trend logs fill, subscriptions fire, and the example targets react to
writes and forces.

- Write `AHU-1/Setpoints/Supply Air Temperature Setpoint` and supply air follows it.
- Force `AHU-1/Commands/Supply Fan Speed Command` and pressure, flow, and HVAC kW follow it.
- Write the supply setpoint to 30 and the **High Supply Air Temperature** alarm fires. Write 15 to
  clear it, then acknowledge it in WorkStation.

The schedule follows the server clock, so a server left at UTC is occupied from 07:00 to 19:00 UTC
on weekdays.

See [simulation/SIMULATION.md](simulation/SIMULATION.md) for the model, every binding, the reactions
to try, and how to change or rebuild the program.

## The paths the examples use

No example has a default target, so pass one with `--path` or `--id`. With this database imported,
these are the suggested targets, and the Postman demo points here.

Table – Suggested target for each example

| Example | Target |
| --- | --- |
| Read and Write | `/Server 1/REST API Examples/AHU-1/Setpoints/Supply Air Temperature Setpoint` |
| Force and Unforce | `/Server 1/REST API Examples/AHU-1/Commands/Supply Fan Speed Command` |
| Subscriptions | `/Server 1/REST API Examples/AHU-1/Sensors/Supply Air Temperature` |
| Postman demo folder | `/Server 1/REST API Examples/AHU-1/Setpoints`. The demo writes one setpoint and restores it, because the Simulation program drives the sensors and a write to them is refused |
| Postman trend chart | The trend logs under `/Server 1/REST API Examples/AHU-1/Trends` |
| Postman air handling unit | `/Server 1/REST API Examples/AHU-1`. Demo 2b reads its Sensors, Setpoints, Commands and Status folders and places each value on a drawing of the unit by its name |

You can always pass a different `--path` or `--id`, or change the Postman variables, to run against
your own objects instead.

## Without the demo database

You do not need this database. The examples work against any server. Use the quickstart to browse
your own tree, find a writable point, and pass its path to the read-write, force, and subscription
examples. The explore and quickstart examples need no specific objects.
