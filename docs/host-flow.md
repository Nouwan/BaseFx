# Node flow: start, heartbeat, dead nodes, stop

## Node starting

```mermaid
flowchart TD
    start([Node starting]) --> node[Write the row of this node]
    node --> workers[Start the workers of every subscription]
    workers --> timers["Start the five timers: heartbeat, dead host check,<br/>postponed check, stale check, unclaimed check"]
    timers --> done([End])
```

A timer only publishes a not-durable event; a subscription with one worker does the work. The heartbeat timer runs at
exactly `HeartbeatInterval`; the four checks each run at their interval plus or minus 20%, so the nodes do not all
check at the same moment.

## Heartbeat

```mermaid
flowchart TD
    start([Heartbeat timer elapsed]) --> publish[Publish HeartbeatDue]
    publish --> update[Set LastSeen on the row of this node]
    update --> exists{"Row<br/>updated?"}
    exists -- yes --> done([End])
    exists -- no --> insert[Insert the row]
    insert --> done
```

## Dead nodes

```mermaid
flowchart TD
    start([Dead host check timer elapsed]) --> publish[Publish DeadHostCheckDue]
    publish --> read["Read the nodes without a heartbeat<br/>for NodeTimeout (6 x HeartbeatInterval)"]
    read --> left{"Dead node<br/>left?"}
    left -- no --> done([End])
    left -- yes --> found[Publish DeadHostFound for that node]
    found --> release[Release the events that node holds]
    release --> remove[Remove the row of that node]
    remove --> left
```

Released events belong to nobody and are picked up by the unclaimed check of any node, see [durability-flow.md](durability-flow.md).

## Node stopping

```mermaid
flowchart TD
    start([Node stopping]) --> stop[Stop the workers and the timers]
    stop --> release[Release the events this node holds]
    release --> remove[Remove the row of this node]
    remove --> ok{Succeeded?}
    ok -- yes --> done([End])
    ok -- no --> warn["Log a warning; other nodes take the events over<br/>after NodeTimeout"]
    warn --> done
```
