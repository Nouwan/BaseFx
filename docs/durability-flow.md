# Durability flow: postponed, stale and unclaimed events

Three checks find events of durable subscriptions that are not in a queue and hand each one to the same claim handler.

| Check | Finds events that |
|---|---|
| Postponed | this node holds and whose postponed time has passed |
| Stale | this node holds, are not postponed, and were not touched for `StaleDeliveryTimeout` |
| Unclaimed | nobody holds, are not postponed or whose postponed time has passed, and belong to a durable subscription on this node |

A postponed event carries a time (`NotBefore`) before which it is not handled. Retries after a failed attempt use this.

## A check

```mermaid
flowchart TD
    start([Check timer elapsed]) --> publish["Publish its check event<br/>(PostponedCheckDue, StaleCheckDue or UnclaimedCheckDue)"]
    publish --> read[Read up to 10 events the check looks for,<br/>longest waiting first]
    read --> left{"Event<br/>left?"}
    left -- no --> done([End])
    left -- yes --> found[Publish ClaimableEventFound for that event]
    found --> left
```

## Claiming one event

```mermaid
flowchart TD
    start([ClaimableEventFound received]) --> room{"Queue of its subscription has room<br/>and does not hold the event already?"}
    room -- no --> done([End])
    room -- yes --> reserve["Reserve the event for this node, Attempts + 1<br/>(only if owner and attempts are unchanged)"]
    reserve --> reserved{Reserved?}
    reserved -- no --> done
    reserved -- yes --> enqueue[Put the event in the queue of its subscription]
    enqueue --> done
```

An event that is skipped is found again on the next tick of its check.

## Events held by an unknown node

Every tick of the stale check also releases the events held by a node that has no row in the nodes table. They then
belong to nobody and are picked up by the unclaimed check.
