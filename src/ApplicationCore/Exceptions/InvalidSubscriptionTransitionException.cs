using System;
using Microsoft.eShopWeb.ApplicationCore.Entities.SubscriptionAggregate;

namespace Microsoft.eShopWeb.ApplicationCore.Exceptions;

/// <summary>
/// Raised when UC4 (or UC3) rejects a transition because it is not legal from the
/// subscription's current state (e.g. resuming a subscription that is not paused). Carries the
/// current state so the caller can surface it alongside the rejection, per each UC's failure
/// scenarios ("reject with the current state and the legal transitions; make no provider call").
/// </summary>
public class InvalidSubscriptionTransitionException : Exception
{
    public InvalidSubscriptionTransitionException(SubscriptionLifecycleState currentState, string attemptedAction)
        : base($"Cannot {attemptedAction} - the subscription is currently {currentState}.")
    {
        CurrentState = currentState;
        AttemptedAction = attemptedAction;
    }

    public SubscriptionLifecycleState CurrentState { get; }
    public string AttemptedAction { get; }
}
