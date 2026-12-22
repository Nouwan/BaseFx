# Channel flow: a subscription worker handling a delivery

Every subscription has its own queue and its own workers. Attempts are counted when the delivery is claimed, not here.

```mermaid
flowchart TD
    start([Worker takes a delivery from the queue of its subscription]) --> isDurable{"Subscription<br/>durable?"}

    isDurable -- no --> runOnce["Run handler in a DI scope,<br/>cancel after MaxDuration"]
    runOnce --> onceOk{"Handler<br/>succeeded?"}
    onceOk -- no --> drop[Log a warning, the delivery is dropped]
    onceOk -- yes --> done([End])
    drop --> done

    isDurable -- yes --> past{"Attempts ><br/>MaxAttempts?"}
    past -- yes --> dead[Move the delivery to BaseFx_DeadLetters]
    past -- no --> run["Run handler in a DI scope,<br/>cancel after MaxDuration"]
    run --> ok{"Handler<br/>succeeded?"}
    ok -- yes --> finish[Delete the delivery from BaseFx_Deliveries]
    ok -- no --> last{"Attempts >=<br/>MaxAttempts?"}
    last -- yes --> dead
    last -- no --> retry["Keep it claimed by this node,<br/>postponed until now + backoff"]
    dead --> done
    finish --> done
    retry --> done
```

Deleting, retrying and dead-lettering only touch the row when its `Id`, `LockedBy` and `Attempts` are unchanged; when another node took the delivery over, nothing is written. A postponed delivery that is due is picked up by the postponed check, see [durability-flow.md](durability-flow.md).
