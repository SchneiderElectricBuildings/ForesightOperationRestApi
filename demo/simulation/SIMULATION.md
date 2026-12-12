# Demo Simulation

A Script program makes the demo objects **live**, so the REST API returns changing, realistic
values, subscriptions fire, trend logs fill, and forcing or writing a setpoint produces a visible
reaction.

**The program ships inside the demo database.** Importing `../foresight-rest-api-demo.xml` creates
the program `/Server 1/REST API Examples/Simulation`, already compiled, bound, and assigned to its
task. You do not need to do anything in this folder to get a live demo.

This folder holds the source of that program, `building-simulation.txt`, with its model and every
binding, so you can read how it works, change it, or rebuild it. It drives the demo points from time
of day, an occupancy schedule, and the setpoints and commands, modeling a small building the way the
EcoStruxure Building global demo uses Script programs to animate its own points.

The program is written to the Script language as documented in the *EcoStruxure Building Operation
Programming System Guide* (04-71016-02-en, chapters 36 to 38). It was compiled and tested on
Foresight Operation build 8.0.1.20.

## Why you want it

- **The read-write example target reacts.** Write `AHU-1/Setpoints/Supply Air Temperature Setpoint`
  and `Supply Air Temperature` moves toward it over a few cycles, through the heating and cooling
  valve commands.
- **The force example target reacts.** Force `AHU-1/Commands/Supply Fan Speed Command` and
  `Supply Air Pressure`, `Supply Air Flow`, and `HVAC kW` follow the forced value. Unforce and they
  return to the simulated value.
- **The subscription example sees change.** Subscribe to `AHU-1/Sensors/Supply Air Temperature` and
  the polls return new values.
- **Trend logs fill and the Postman chart moves**, because the points actually change.

## How the program runs

The program is a single unlabeled line with no `Goto` and no `Wait`, so all of its statements run
once on every cycle of the task the program is assigned to. Task 4 gives a 5 second cycle. The
program reads the decimal hour (`HOD`), the weekday (`Weekday`, where 1 is Sunday), and the clock
minute and second from the server.

## The model

`Daylight` is a 0 to 1 midday-peaked factor, and `Occupied` is 1 on Monday to Friday from 07:00 to
19:00. A small random `Noise` term varies each cycle so values are never flat.

### AHU-1

The fan command is operator and force controlled. The program **reads** it and never writes it, so a
force on it always wins, which is what makes the force example visible.

| Point | Behavior |
| --- | --- |
| Supply Air Temperature | Approaches the supply air temperature setpoint over a few cycles, within the capacity of the coils (12 K of cooling, 15 K of heating). Follows return air when the fan is off |
| Supply Air Pressure | Fan speed command times a duct constant. Reacts to the fan command, forced or not |
| Supply Air Flow | Fan speed command times a flow constant. Reacts to the fan command |
| Mixed Air Temperature | Damper-weighted blend of outdoor and return air |
| Return Air Temperature | Occupied temperature setpoint plus an offset |
| Outdoor Air Temperature | Daily profile, coolest overnight, warmest mid-afternoon |
| Supply and Return Air Humidity | Occupancy-driven, with noise |
| CO2 Level | Rises with occupancy, falls as the outdoor air damper opens. Sits near 820 ppm when occupied with the default 800 ppm setpoint |
| Filter Differential Pressure | Rises with air flow. Filter Status trips above 200 Pa, which this model does not reach, so write or force the point to raise the Dirty Filter alarm |
| Heating Valve Command, Cooling Valve Command | The control output that drives supply air to setpoint. Gated by Heating Enable and Cooling Enable |
| Outdoor Air Damper Command | Demand-controlled ventilation. Opens with occupancy and a stricter CO2 setpoint |
| Return Fan Speed Command | Tracks the supply fan, offset down |
| Supply Fan Status | On when the fan is started and commanded above 5 percent |
| Occupancy Mode, Unit Mode, Unit Status | Derived from the schedule and the active coil or economizer |
| In Alarm | Set when supply air runs more than 5 degrees above setpoint, or the filter is dirty |

### IoT Sensors

Both zones get lively environmental values, being a temperature near the occupied setpoint, occupancy-driven
CO2 and sound, a daylight-plus-occupancy illuminance, low and slightly noisy PM2.5, and a steady
battery level. Zone 2, the meeting rooms, is occupied in alternate minutes, and its CO2 builds up
and decays over a few minutes.

### Loads and Site Summary

The program drives instantaneous loads (`Site Summary/Loads`), rolls them up into the site KPIs,
and totals them into the running counters the energy meters monitor.

| Point | Behavior |
| --- | --- |
| HVAC kW | Fan plus coil load |
| Lighting kW | Occupancy, reduced by daylight |
| Small Power kW, EV Charging kW | Occupancy-driven |
| Solar kW | Daylight profile, zero at night |
| Water Flow, Gas Flow | Occupancy and weather driven |
| Total Electrical Load kW | Sum of the electrical loads |
| Renewable Generation kW | The solar load |
| Total Utility kW | Load minus solar |
| Carbon Intensity | Daily profile, lower when solar is high |
| Average Space Temperature, Average Space Humidity | Mean of the two zones |
| Occupied Zones | Count of occupied zones |

## Rebuild it in WorkStation

The demo database already contains the program, so follow these steps only to rebuild it by hand or
to change the code. A Script license is required to open Script Editor.

To change the code of the imported program, open `Simulation` in Script Editor, edit or replace the
code, click **Check**, and click **Save**. The existing bindings are kept.

To build the program from nothing, follow all the steps.

1. In the System Tree, select `/Server 1/REST API Examples`. On the **File** menu, point to **New**,
   click **Program**, select **Script Program**, and name it `Simulation`.
2. Select the program and, on the **Actions** menu, click **Edit**.
3. In Script Editor, click the Script menu button, point to **Import**, click **Text**, and select
   `building-simulation.txt`. You can also paste the file contents.
4. Open the Bindings view and bind each variable using the relative paths in the tables below,
   for example `../AHU-1/Setpoints/CO2 Setpoint/Value`.
5. Click **Check**, resolve any compiler message, and click **Save**. A program saved with errors
   does not run.
6. In the program properties, set **Task** to Task 4 (5 seconds).
7. To make the meters accumulate, bind each meter's **Monitored variable** to its counter on the
   program, as in the meter counters table.
8. Bind the trend logs and alarms as in the trend logs and alarms table.

**Minimum viable.** Keep the AHU-1 part of the program, delete the IoT, Loads, Site Summary, and
Meter counters parts together with their declarations, and bind only the AHU-1 variables. That
alone makes the three example targets react.

The full program declares 74 bound variables and 42 local variables, and compiles as one program.

### AHU-1 bindings

Bindings are relative to the program and end in the `Value` property. The paths below assume the
program is `/Server 1/REST API Examples/Simulation`, so `..` is the `REST API Examples` folder. An
input is read by the program. An output is written by the program.

| Variable | Binding | Direction |
| --- | --- | --- |
| SupplyTempSp | `../AHU-1/Setpoints/Supply Air Temperature Setpoint/Value` | Input |
| Co2Sp | `../AHU-1/Setpoints/CO2 Setpoint/Value` | Input |
| OccTempSp | `../AHU-1/Setpoints/Occupied Temperature Setpoint/Value` | Input |
| FanCmd | `../AHU-1/Commands/Supply Fan Speed Command/Value` | Input |
| FanStart | `../AHU-1/Commands/Supply Fan Start Stop/Value` | Input |
| HeatEnable | `../AHU-1/Commands/Heating Enable/Value` | Input |
| CoolEnable | `../AHU-1/Commands/Cooling Enable/Value` | Input |
| OutdoorTemp | `../AHU-1/Sensors/Outdoor Air Temperature/Value` | Output |
| ReturnTemp | `../AHU-1/Sensors/Return Air Temperature/Value` | Output |
| MixedTemp | `../AHU-1/Sensors/Mixed Air Temperature/Value` | Output |
| SupplyTemp | `../AHU-1/Sensors/Supply Air Temperature/Value` | Output |
| SupplyHum | `../AHU-1/Sensors/Supply Air Humidity/Value` | Output |
| ReturnHum | `../AHU-1/Sensors/Return Air Humidity/Value` | Output |
| SupplyPres | `../AHU-1/Sensors/Supply Air Pressure/Value` | Output |
| SupplyFlow | `../AHU-1/Sensors/Supply Air Flow/Value` | Output |
| Co2Level | `../AHU-1/Sensors/CO2 Level/Value` | Output |
| FilterDp | `../AHU-1/Sensors/Filter Differential Pressure/Value` | Output |
| FanStatus | `../AHU-1/Sensors/Supply Fan Status/Value` | Output |
| FilterStatus | `../AHU-1/Sensors/Filter Status/Value` | Output |
| ReturnFanCmd | `../AHU-1/Commands/Return Fan Speed Command/Value` | Output |
| HeatValve | `../AHU-1/Commands/Heating Valve Command/Value` | Output |
| CoolValve | `../AHU-1/Commands/Cooling Valve Command/Value` | Output |
| DamperCmd | `../AHU-1/Commands/Outdoor Air Damper Command/Value` | Output |
| OccMode | `../AHU-1/Status/Occupancy Mode/Value` | Output |
| UnitMode | `../AHU-1/Status/Unit Mode/Value` | Output |
| UnitStatus | `../AHU-1/Status/Unit Status/Value` | Output (String) |
| AlarmFlag | `../AHU-1/Status/In Alarm/Value` | Output |

`AHU-1/Setpoints/Supply Air Pressure Setpoint` is not used by the simulation. It stays a plain
writable point.

### IoT Sensors bindings

All are outputs.

| Variable | Binding |
| --- | --- |
| Z1Temp | `../IoT Sensors/Zone 1/Temperature/Value` |
| Z1Hum | `../IoT Sensors/Zone 1/Humidity/Value` |
| Z1Co2 | `../IoT Sensors/Zone 1/CO2/Value` |
| Z1Lux | `../IoT Sensors/Zone 1/Illuminance/Value` |
| Z1Snd | `../IoT Sensors/Zone 1/Sound Level/Value` |
| Z1Pm | `../IoT Sensors/Zone 1/PM2.5/Value` |
| Z1Occ | `../IoT Sensors/Zone 1/Occupancy/Value` |
| Z1Bat | `../IoT Sensors/Zone 1/Battery Level/Value` |
| Z2Temp | `../IoT Sensors/Zone 2/Temperature/Value` |
| Z2Hum | `../IoT Sensors/Zone 2/Humidity/Value` |
| Z2Co2 | `../IoT Sensors/Zone 2/CO2/Value` |
| Z2Lux | `../IoT Sensors/Zone 2/Illuminance/Value` |
| Z2Snd | `../IoT Sensors/Zone 2/Sound Level/Value` |
| Z2Pm | `../IoT Sensors/Zone 2/PM2.5/Value` |
| Z2Occ | `../IoT Sensors/Zone 2/Occupancy/Value` |
| Z2Bat | `../IoT Sensors/Zone 2/Battery Level/Value` |

### Loads and Site Summary bindings

All are outputs.

| Variable | Binding |
| --- | --- |
| HvacKw | `../Site Summary/Loads/HVAC kW/Value` |
| LightKw | `../Site Summary/Loads/Lighting kW/Value` |
| SmallKw | `../Site Summary/Loads/Small Power kW/Value` |
| EvKw | `../Site Summary/Loads/EV Charging kW/Value` |
| SolarKw | `../Site Summary/Loads/Solar kW/Value` |
| WaterFlow | `../Site Summary/Loads/Water Flow/Value` |
| GasFlow | `../Site Summary/Loads/Gas Flow/Value` |
| TotalLoad | `../Site Summary/Total Electrical Load kW/Value` |
| TotalUtility | `../Site Summary/Total Utility kW/Value` |
| Renewable | `../Site Summary/Renewable Generation kW/Value` |
| CarbonInt | `../Site Summary/Carbon Intensity/Value` |
| MeanTemp | `../Site Summary/Average Space Temperature/Value` |
| MeanHum | `../Site Summary/Average Space Humidity/Value` |
| OccZones | `../Site Summary/Occupied Zones/Value` |
| EnergyInt | `../Site Summary/Energy Use Intensity/Value` |

### Meter counters

The energy meters are consumption monitors (`meter.MeterObject`). A consumption monitor reads a
running total, the way a real meter reports kWh, and works out the hourly, daily, and monthly
consumption itself. It must not be bound to an instantaneous kW value, because every drop in the
value would be read as a meter rollover.

The program therefore keeps one counter per meter. Bind each meter's **Monitored variable**
straight to the counter on the program. The binding is set on the meter, so it is relative to
the meter, which sits one level deeper than the program.

| Meter (`Energy Meters/`) | Monitored variable | Counts |
| --- | --- | --- |
| Main Incomer | `../../Simulation/MainKwh` | Total electrical load, kWh |
| HVAC | `../../Simulation/HvacKwh` | HVAC load, kWh |
| Lighting | `../../Simulation/LightKwh` | Lighting load, kWh |
| Small Power | `../../Simulation/SmallKwh` | Small power load, kWh |
| EV Charging | `../../Simulation/EvKwh` | EV charging load, kWh |
| Solar PV | `../../Simulation/SolarKwh` | Solar generation, kWh |
| Water | `../../Simulation/WaterM3` | Water flow, cubic meters |
| Gas | `../../Simulation/GasM3` | Gas flow, cubic meters |

Each counter adds the load times the seconds since the previous cycle, read from the server
clock, so the totals are right for any Task setting.

**A program output is not kept through a server restart.** Without a remedy, every counter would
restart at zero, each meter would see its counter fall, and the meter would stop in the mode
**Confirm Meter Settings** with the warning "Monitored source value roll over and abnormal value
change". The program therefore reads each meter's last reading back once after a restart and
continues from it. Bind these eight inputs on the program.

| Variable | Binding | Direction |
| --- | --- | --- |
| MainSeed | `../Energy Meters/Main Incomer/MonitoredValue` | Input |
| HvacSeed | `../Energy Meters/HVAC/MonitoredValue` | Input |
| LightSeed | `../Energy Meters/Lighting/MonitoredValue` | Input |
| SmallSeed | `../Energy Meters/Small Power/MonitoredValue` | Input |
| EvSeed | `../Energy Meters/EV Charging/MonitoredValue` | Input |
| SolarSeed | `../Energy Meters/Solar PV/MonitoredValue` | Input |
| WaterSeed | `../Energy Meters/Water/MonitoredValue` | Input |
| GasSeed | `../Energy Meters/Gas/MonitoredValue` | Input |

If a meter does stop in **Confirm Meter Settings**, run the **Confirm meter settings** command on
it in WorkStation.

### Trend logs and alarms

These bindings are set on the trend log or the alarm, relative to it.

| Object (`AHU-1/`) | Property | Binding | Settings |
| --- | --- | --- | --- |
| Trends/Supply Air Temperature Trend | Logged variable | `../../Sensors/Supply Air Temperature/Value` | Change of value, delta 0.5 |
| Trends/Supply Fan Speed Trend | Logged variable | `../../Commands/Supply Fan Speed Command/Value` | Change of value, delta 0.5 |
| Alarms/High Supply Air Temperature | Monitored variable | `../../Sensors/Supply Air Temperature/Value` | Out of range alarm, upper limit 25, lower limit 5, deadband 1, delay 15 seconds |
| Alarms/Dirty Filter | Monitored variable | `../../Sensors/Filter Status/Value` | Change of state alarm, trigger value 1 |
| Alarms/Supply Fan Failure | Monitored variable | `../../Sensors/Supply Fan Status/Value` | Change of state alarm, trigger value 0, delay 15 seconds |
| Alarms/Supply Fan Failure | Shunt variable 1 | `../../Commands/Supply Fan Start Stop/Value` | Inverted, so the alarm is shunted while the fan is commanded off |

## Things to know

- **A point written by the program cannot be changed by a plain write.** The program sets it again
  on the next cycle. Force the point instead, which is what the force example does.
- **Weekends are unoccupied.** On Saturday and Sunday the building sits in standby, so occupancy
  driven values stay at their base level. The setpoint and fan reactions work on any day.
- **The program limits its inputs.** The server accepts any number in a setpoint, including a
  value that is not a number. The model uses the supply setpoint within 5 to 35, the occupied
  setpoint within 15 to 28, the CO2 setpoint within 400 to 2000, and the fan command within 0 to
  100. The point itself still shows what was written.
- **A cleared alarm waits for acknowledgement.** After the condition clears, the alarm stays in
  the reset state in the Alarms pane until an operator acknowledges it.
- **The schedule follows the server clock.** `HOD` and `Weekday` use the time zone the server is
  set to. On a server left at UTC, the occupied hours shift by the local offset.
- **Heating Enable and Cooling Enable gate the coils.** With Heating Enable at 0, raising the
  supply setpoint cannot lift supply air above the mixed air temperature. The demo ships with
  both enabled.
- **The Script language has many reserved words.** If you rename a variable, avoid short names such
  as `Sat`, `Min`, `Max`, `Tod`, `Start`, and `Status`, which are keywords.

## Try the reactions

- Write `Supply Air Temperature Setpoint` to 12, wait a few cycles, and read `Supply Air Temperature`
  and `Cooling Valve Command`. Set it to 20 and watch them swing the other way.
- Force `Supply Fan Speed Command` to 100 and read `Supply Air Pressure`, `Supply Air Flow`, and
  `Site Summary/Loads/HVAC kW`. Unforce and they return to the simulated value.
- Lower `CO2 Setpoint` and watch `Outdoor Air Damper Command` open and `CO2 Level` fall.
- Write `Supply Air Temperature Setpoint` to 30 and wait for `High Supply Air Temperature` to go
  into alarm once supply air passes 25. Write 15 to reset it.
- Force `Sensors/Supply Fan Status` to 0 and `Supply Fan Failure` goes into alarm after 15 seconds.
  Force `Sensors/Filter Status` to 1 for `Dirty Filter`. Unforce to reset.

These are exactly what the read-write, force, and subscription examples exercise.
