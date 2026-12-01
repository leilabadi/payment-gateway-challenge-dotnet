namespace PaymentGateway.Application.Payments.Exceptions;

public class AcquirerException(string message, Exception? innerException = null)
    : Exception(message, innerException);

public class AcquirerUnavailableException(string message, Exception? innerException = null)
    : AcquirerException(message, innerException);

public class AcquirerTimeoutException(string message)
    : AcquirerException(message);