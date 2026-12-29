using Xunit;

// Diálogos e tema são estado compartilhado por processo (DialogCoordinator é
// estático e ThemeService é singleton): classes em paralelo abriam diálogos
// concorrentes e a guarda de diálogo único derrubava testes uns dos outros.
// Sequencial mantém o run determinístico (rubrica C6).
[assembly: CollectionBehavior(DisableTestParallelization = true)]