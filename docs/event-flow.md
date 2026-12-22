# Event flow: publishing

## Publishing from an entity (`entity.Events.Publish`)

```mermaid
flowchart TD
    start([SaveChanges called]) --> outbox{"Tracked entity with<br/>published events left?"}
    outbox -- no --> claim["Claim for this node as many of the new deliveries<br/>as each subscription queue has room for"]
    outbox -- yes --> create["Create one delivery per subscription<br/>of the event"]
    create --> durable["Add the deliveries of durable subscriptions<br/>to the change set"]
    durable --> outbox
    claim --> save[EF Core saves entities and deliveries together]
    save --> saved{Saved?}
    saved -- no --> keep["Events stay on the entity<br/>for the next save"]
    keep --> done([End])
    saved -- yes --> transaction{"Inside a transaction<br/>of the caller?"}
    transaction -- no --> enqueue["Put the claimed and the not-durable deliveries<br/>in the queue of their subscription"]
    transaction -- yes --> committed{Transaction committed?}
    committed -- yes --> enqueue
    committed -- no --> discard[Discard the deliveries]
    discard --> done
    enqueue --> done
```

Stored deliveries that were not claimed, because the queue of their subscription was full, stay in `BaseFx_Deliveries` and are picked up by the unclaimed check, see [durability-flow.md](durability-flow.md).

## Publishing without an entity (`EventPublisher.PublishAsync`)

```mermaid
flowchart TD
    start([PublishAsync called]) --> create["Create one delivery per subscription<br/>of the event"]
    create --> durable{"Any durable<br/>subscription?"}
    durable -- no --> enqueue["Put the claimed and the not-durable deliveries<br/>in the queue of their subscription"]
    durable -- yes --> claim["Claim for this node as many deliveries<br/>as each subscription queue has room for"]
    claim --> save[Store the durable deliveries in a save of their own]
    save --> saved{Saved?}
    saved -- no --> fail([Throw, nothing is handed over])
    saved -- yes --> enqueue
    enqueue --> done([End])
```
