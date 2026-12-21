using FluentValidation;

namespace Lynxford.Conventions.Tests.Samples;

// An app's own base for its validators: the convention must look through it.
internal abstract class AppValidator<T> : AbstractValidator<T>;
