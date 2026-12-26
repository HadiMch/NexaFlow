import {
  ArrowUpRight,
  ChartNoAxesCombined,
  Package,
  UsersRound,
  PenLine,
  Sparkles,
} from "lucide-react";

const suggestions = [
  {
    title: "Business performance",
    description: "Understand your current workspace and identify opportunities.",
    prompt: "Analyze my current business performance and recommend improvements.",
    icon: ChartNoAxesCombined,
  },
  {
    title: "Inventory intelligence",
    description: "Identify stock concerns and improve inventory planning.",
    prompt: "Analyze my inventory using the available business data.",
    icon: Package,
  },
  {
    title: "Customer insights",
    description: "Explore customer management and engagement opportunities.",
    prompt: "How can I improve customer management based on my available workspace data?",
    icon: UsersRound,
  },
  {
    title: "Work smarter",
    description: "Get help with writing, planning, research and problem-solving.",
    prompt: "How can you help me improve my daily productivity?",
    icon: PenLine,
  },
];

interface AiStudioWelcomeProps {
  onSelect: (prompt: string) => void;
}

export default function AiStudioWelcome({
  onSelect,
}: AiStudioWelcomeProps) {
  return (
    <div className="nf-ai-welcome">
      <div className="nf-ai-welcome-brand">
        <Sparkles size={30} aria-hidden="true" />
      </div>

      <h1>How can I help you today?</h1>

      <p className="nf-ai-welcome-description">
        Your intelligent workspace companion for business insights,
        productivity and everyday questions.
      </p>

      <div className="nf-ai-prompt-grid">
        {suggestions.map((item) => {
          const Icon = item.icon;

          return (
            <button
              key={item.title}
              type="button"
              className="nf-ai-prompt-card nf-focusable"
              onClick={() => onSelect(item.prompt)}
            >
              <div className="nf-ai-prompt-heading">
                <span className="nf-ai-prompt-icon">
                  <Icon size={19} aria-hidden="true" />
                </span>
                <ArrowUpRight size={15} aria-hidden="true" />
              </div>

              <strong>{item.title}</strong>
              <span>{item.description}</span>
            </button>
          );
        })}
      </div>
    </div>
  );
}
