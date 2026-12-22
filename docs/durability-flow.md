# Durability flow: postponed, stale and unclaimed deliveries

Three checks find deliveries of durable subscriptions that are not in a queue and hand each one to the same claim
subscription.

| Check | Finds deliveries that |
|---|---|
| Postponed | this node claimed and whose postponed time has passed |
| Stale | this node claimed, are not postponed, and were not touched for `StaleDeliveryTimeout` |
| Unclaimed | no node claimed, are not postponed or whose postponed time has passed, and belong to a durable subscription on this node |

A postponed delivery carries a time (`NotBefore`) before which it is not handled. Retries after a failed attempt use this.

## A check

```mermaid
flowchart TD
    start([Check timer elapsed]) --> publish["Publish its check event<br/>(PostponedCheckDue, StaleCheckDue or UnclaimedCheckDue)"]
    publish --> read[Read up to 10 deliveries the check looks for,<br/>longest waiting first]
    read --> left{"Delivery<br/>left?"}
    left -- no --> done([End])
    left -- yes --> found[Publish ClaimableEventFound for that delivery]
    found --> left
```

## Claiming one delivery

```mermaid
flowchart TD
    start([ClaimableEventFound received]) --> room{"Queue of its subscription has room<br/>and does not hold the delivery already?"}
    room -- no --> done([End])
    room -- yes --> claim["Claim the delivery for this node, Attempts + 1<br/>(only if LockedBy and Attempts are unchanged)"]
    claim --> claimed{Claimed?}
    claimed -- no --> done
    claimed -- yes --> enqueue[Put the delivery in the queue of its subscription]
    enqueue --> done
```

A delivery that is skipped is found again on the next tick of its check.

## Deliveries claimed by an unknown node

Every tick of the stale check also releases the deliveries claimed by a node that has no row in
`BaseFx_Nodes`. They are then unclaimed and are picked up by the unclaimed check.
