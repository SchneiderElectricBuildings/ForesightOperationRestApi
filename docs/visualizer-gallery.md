# Visualizer Gallery

Every request in the **Demo (Visualizer)** folder of the [Postman collection](using-the-postman-collection.md)
renders its response in the **Visualize** tab. These images show each one, drawn from real responses of
a Foresight Operation server running the [demo database](../demo/README.md). The visualizations follow
the light or dark theme of the operating system, and they load nothing from the internet. To see every
image on one page, open the [images folder](../images/visualizers/).

## The air handling unit

*Demo 2b* reads the Sensors, Setpoints, Commands and Status folders of AHU-1 and places every value on a
drawing of the unit. The fans turn when the supply fan runs, the damper blades follow the damper
command, and each coil fills with color as its valve opens. A switch above the drawing chooses between a
3D cutaway and a 2D schematic of the same values.

![Demo 2b, the 3D cutaway of the air handling unit with turning fans](../images/visualizers/demo2b-air-handler.gif)

| 3D cutaway, light theme | 2D schematic |
| --- | --- |
| ![Demo 2b in the light theme](../images/visualizers/demo2b-air-handler-3d-light.png) | ![Demo 2b as a 2D schematic](../images/visualizers/demo2b-air-handler-2d.png) |

## Trend log history

*Demo 5* charts the last 24 hours of a trend log, with the time-weighted average, the excursions, an
hour by hour heat map and the distribution of the values. Hover the chart to read any point.

![Demo 5, the crosshair moving across the trend chart](../images/visualizers/demo5-trend-crosshair.gif)

## Value-change subscriptions

*Demo 3a* subscribes to the setpoints, *Demo 3c* writes one of them, and *Demo 3b* receives the change
by long poll.

![Demo 3, subscribe, write and receive the change](../images/visualizers/demo3-subscription.gif)

## Every demo

| Request | What it shows |
| --- | --- |
| Demo 0 | [The demo folder and its points](../images/visualizers/demo0-discover.png) |
| Demo 0b | [The trend logs of the unit](../images/visualizers/demo0b-trend-log.png) |
| Demo 1 | [The object tree](../images/visualizers/demo1-object-tree.png) |
| Demo 2 | [Live values with their history in this run](../images/visualizers/demo2-live-values.png) |
| Demo 2b | [The air handling unit, 3D cutaway](../images/visualizers/demo2b-air-handler-3d.png) and [2D schematic](../images/visualizers/demo2b-air-handler-2d.png) |
| Demo 3a | [The subscription is created](../images/visualizers/demo3a-subscribe.png) |
| Demo 3b | [The first values](../images/visualizers/demo3b-wait.png) and [the change arriving](../images/visualizers/demo3b-change.png) |
| Demo 3c | [The write that triggers the change](../images/visualizers/demo3c-write.png) |
| Demo 3d | [The subscription is deleted](../images/visualizers/demo3d-unsubscribe.png) |
| Demo 3e | [The demo point is restored](../images/visualizers/demo3e-restore.png) |
| Demo 4 | [The event log of the last 24 hours](../images/visualizers/demo4-event-log.png) |
| Demo 5 | [The trend log chart](../images/visualizers/demo5-trend-log.png), also in the [light theme](../images/visualizers/demo5-trend-log-light.png) |
| Demo 6a | [The REST API refuses to disable itself](../images/visualizers/demo6a-refusal.png) |
| Demo 6b | [The refusal in the event log](../images/visualizers/demo6b-audit.png) |
| Demo 7 | [The specification and its operations](../images/visualizers/demo7-specification.png), and [the page shown outside the access window](../images/visualizers/demo7-access-window.png) |
| Force a value | [The force and its result](../images/visualizers/force-value.png) |

The event log images keep only the events of the demo objects and the REST API itself.

## See also

- [Using the Postman Collection](using-the-postman-collection.md)
- [Error Reference](error-reference.md)
