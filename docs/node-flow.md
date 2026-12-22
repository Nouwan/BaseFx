# Node flow: start, heartbeat, dead nodes, stop

## Node starting

```mermaid
flowchart TD
    start([Node starting]) --> node[Write the row of this node<br/>to BaseFx_Nodes]
    node --> workers[Start the workers of every subscription]
    workers --> timers["Start the five timers: heartbeat, dead node check,<br/>postponed check, stale check, unclaimed check"]
    timers --> done([End])
```

A timer only publishes an event; a not-durable subscription with one worker handles it. The heartbeat timer runs at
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
    start([Dead node check timer elapsed]) --> publish[Publish DeadNodeCheckDue]
    publish --> read["Read the nodes without a heartbeat<br/>for NodeTimeout (6 x HeartbeatInterval)"]
    read --> left{"Dead node<br/>left?"}
    left -- no --> done([End])
    left -- yes --> found[Publish DeadNodeFound for that node]
    found --> release[Release the deliveries that node claimed]
    release --> remove[Remove the row of that node]
    remove --> left
```

Released deliveries are unclaimed and are picked up by the unclaimed check of any node, see [durability-flow.md](durability-flow.md).

## Node stopping

```mermaid
flowchart TD
    start([Node stopping]) --> stop[Stop the workers and the timers]
    stop --> release[Release the deliveries this node claimed]
    release --> remove[Remove the row of this node]
    remove --> ok{Succeeded?}
    ok -- yes --> done([End])
    ok -- no --> warn["Log a warning; other nodes take the deliveries over<br/>after NodeTimeout"]
    warn --> done
```
