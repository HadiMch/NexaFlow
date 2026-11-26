export default function VerificationLayout({
  children,
}: {
  children: React.ReactNode;
}) {
  return (
    <main className="flex min-h-screen items-center justify-center px-4 py-10">
      <section className="nf-surface flex w-full max-w-lg flex-col items-center gap-5 p-6 text-center sm:p-8">
        {children}
      </section>
    </main>
  );
}
