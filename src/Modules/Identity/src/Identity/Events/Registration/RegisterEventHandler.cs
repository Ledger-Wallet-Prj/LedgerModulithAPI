// using Identity.Contracts;
// using Identity.Data;
// using Identity.Identity.Exceptions;
// using Identity.Identity.Models;
// using Microsoft.EntityFrameworkCore;
// using Microsoft.Extensions.Logging;
// using Npgsql;
// using Wolverine.EntityFrameworkCore;
//
// namespace Identity.Identity.Events.Registration;
//
// public sealed class RegisterEventHandler(IDbContextOutbox<IdentityContext> outbox, ILogger<RegisterEventHandler> logger)
//     : IAuthEventHandler
// {
//     public string EventType => KeycloakEventTypes.Register;
//
//     public async Task HandleAsync(KeycloakEnvelope eventEnvolope, CancellationToken ct)
//     {
//         IdentityContext db = outbox.DbContext;
//
//         string? subject = eventEnvolope.Data.UserId;
//         if (string.IsNullOrWhiteSpace(subject))
//             throw new InvalidEventException("REGISTER event without user_id");
//
//         DateTimeOffset timestamp = eventEnvolope.Timestamp;
//         
//         if (await db.Customers.AnyAsync(c => c.KeycloakSubject == subject, ct))
//         {
//             logger.LogInformation("Customer {Subject} already exists, skipping (event {EventId})", subject, eventEnvolope.EventId);
//             return;
//         }
//
//         Dictionary<string, string> eventDetails = eventEnvolope.Data.Details ?? [];
//         eventDetails.TryGetValue("email", out string? email);
//         eventDetails.TryGetValue("first_name", out string? first);
//         eventDetails.TryGetValue("last_name", out string? last);
//         eventDetails.TryGetValue("phoneNumber", out string? phoneNumber);
//
//         if (string.IsNullOrWhiteSpace(email))
//             throw new InvalidEventException("REGISTER event without email");
//
//         Customer customer = new()
//         {
//             Id = Guid.CreateVersion7(),
//             KeycloakSubject = subject,
//             Email = email,
//             FirstName = first ?? "",
//             LastName = last ?? "",
//             PhoneNumber = phoneNumber ?? "",
//             Status = CustomerStatus.Active,
//             CreatedAt = timestamp
//         };
//         
//         db.Customers.Add(customer);
//         
//         // Goes into the outbox table in the SAME transaction as the customer row.
//         await outbox.PublishAsync(new CustomerRegistered(
//             customer.Id,
//             customer.Email,
//             customer.FirstName,
//             customer.LastName,
//             customer.CreatedAt));
//
//         try
//         {
//             // One commit: customer row + outbox row. Messages are flushed after commit.
//             await outbox.SaveChangesAndFlushMessagesAsync(ct);   
//             logger.LogInformation("Customer {Subject} registered", subject);
//         }
//         catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
//         {
//             // Duplicate delivery: the transaction rolled back, so no customer and no outbox message.
//             logger.LogInformation("Duplicate REGISTER for {Subject} ignored", subject);
//         }
//     }
// }
