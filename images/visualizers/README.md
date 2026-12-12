# Visualizer Gallery

Every request in the **Demo (Visualizer)** folder of the
[Postman collection](../../docs/using-the-postman-collection.md) renders its response in the
**Visualize** tab. This page shows each one, drawn from real responses of a Foresight Operation server
running the [demo database](../../demo/README.md). Select an image to open it at full size. The
[Visualizer Gallery guide](../../docs/visualizer-gallery.md) describes what each demo does.

## Discover the demo

| Demo 0, the demo folder and its points | Demo 0b, the trend logs of the unit |
| --- | --- |
| [![Demo 0, the demo folder and its points](demo0-discover.png)](demo0-discover.png) | [![Demo 0b, the trend logs of the unit](demo0b-trend-log.png)](demo0b-trend-log.png) |

| Demo 1, the object tree | Demo 2, live values with their history in this run |
| --- | --- |
| [![Demo 1, the object tree](demo1-object-tree.png)](demo1-object-tree.png) | [![Demo 2, live values](demo2-live-values.png)](demo2-live-values.png) |

## The air handling unit

Demo 2b places every value of AHU-1 on a drawing of the unit, as a 3D cutaway or a 2D schematic.

[![Demo 2b, the 3D cutaway with turning fans](demo2b-air-handler.gif)](demo2b-air-handler.gif)

| 3D cutaway, dark theme | 3D cutaway, light theme |
| --- | --- |
| [![Demo 2b, 3D cutaway in the dark theme](demo2b-air-handler-3d.png)](demo2b-air-handler-3d.png) | [![Demo 2b, 3D cutaway in the light theme](demo2b-air-handler-3d-light.png)](demo2b-air-handler-3d-light.png) |

| 2D schematic | Force a value |
| --- | --- |
| [![Demo 2b, the 2D schematic](demo2b-air-handler-2d.png)](demo2b-air-handler-2d.png) | [![Force a value and its result](force-value.png)](force-value.png) |

## Value-change subscriptions

Demo 3a subscribes to the setpoints, Demo 3c writes one of them, and Demo 3b receives the change by
long poll.

[![Demo 3, subscribe, write and receive the change](demo3-subscription.gif)](demo3-subscription.gif)

| Demo 3a, the subscription is created | Demo 3b, the first values |
| --- | --- |
| [![Demo 3a, the subscription is created](demo3a-subscribe.png)](demo3a-subscribe.png) | [![Demo 3b, the first values](demo3b-wait.png)](demo3b-wait.png) |

| Demo 3c, the write that triggers the change | Demo 3b, the change arriving |
| --- | --- |
| [![Demo 3c, the write](demo3c-write.png)](demo3c-write.png) | [![Demo 3b, the change arriving](demo3b-change.png)](demo3b-change.png) |

| Demo 3d, the subscription is deleted | Demo 3e, the demo point is restored |
| --- | --- |
| [![Demo 3d, the subscription is deleted](demo3d-unsubscribe.png)](demo3d-unsubscribe.png) | [![Demo 3e, the demo point is restored](demo3e-restore.png)](demo3e-restore.png) |

## History

Demo 5 charts the last 24 hours of a trend log. Hover the chart to read any point.

[![Demo 5, the crosshair moving across the trend chart](demo5-trend-crosshair.gif)](demo5-trend-crosshair.gif)

| Demo 5, dark theme | Demo 5, light theme |
| --- | --- |
| [![Demo 5 in the dark theme](demo5-trend-log.png)](demo5-trend-log.png) | [![Demo 5 in the light theme](demo5-trend-log-light.png)](demo5-trend-log-light.png) |

Demo 4 summarizes the event log of the last 24 hours.

[![Demo 4, the event log of the last 24 hours](demo4-event-log.png)](demo4-event-log.png)

## The control plane and the specification

| Demo 6a, the REST API refuses to disable itself | Demo 6b, the refusal in the event log |
| --- | --- |
| [![Demo 6a, the refusal](demo6a-refusal.png)](demo6a-refusal.png) | [![Demo 6b, the refusal in the event log](demo6b-audit.png)](demo6b-audit.png) |

| Demo 7, the specification and its operations | Demo 7, outside the access window |
| --- | --- |
| [![Demo 7, the specification](demo7-specification.png)](demo7-specification.png) | [![Demo 7, outside the access window](demo7-access-window.png)](demo7-access-window.png) |

The event log images keep only the events of the demo objects and the REST API itself.
