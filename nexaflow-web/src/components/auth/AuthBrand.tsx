import { Layers3 } from "lucide-react";

export default function AuthBrand() {
  return (
    <div className="nf-auth-brand" role="img" aria-label="NexaFlow">
      <span className="nf-auth-brand-mark" aria-hidden="true">
        <Layers3 size={25} strokeWidth={2.1} />
      </span>

      <span className="nf-auth-brand-copy">
        <span className="nf-auth-brand-name">NexaFlow</span>
        <span className="nf-auth-brand-caption">Business workspace</span>
      </span>
    </div>
  );
}