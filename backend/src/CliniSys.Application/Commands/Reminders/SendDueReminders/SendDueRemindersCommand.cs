using CliniSys.Application.Common.Interfaces;
using MediatR;

namespace CliniSys.Application.Commands.Reminders.SendDueReminders;

/// <summary>Command to send the appointment reminders that are due.</summary>
public record SendDueRemindersCommand : ICommand<Unit>;
