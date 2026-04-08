namespace PlayerService.Application.Abstractions.Messaging;

public interface IQuery<TResponse> where TResponse : notnull;
