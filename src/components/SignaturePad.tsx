import { useRef } from "react";
import { hasStroke, pointerCaptured } from "../services/personnelSignOffs";

export function SignaturePad({
  onChange,
}: {
  onChange: (strokes: string, pointer: string) => void;
}) {
  const canvasRef = useRef<HTMLCanvasElement>(null);
  const drawing = useRef(false);
  const points = useRef<string[]>([]);
  const pointer = useRef("mouse");

  const emit = () => onChange(points.current.join(" "), pointer.current);

  const drawTo = (event: React.PointerEvent<HTMLCanvasElement>) => {
    const canvas = canvasRef.current;
    const context = canvas?.getContext("2d");
    if (!canvas || !context) return;
    const rect = canvas.getBoundingClientRect();
    const scaleX = canvas.width / rect.width;
    const scaleY = canvas.height / rect.height;
    const x = (event.clientX - rect.left) * scaleX;
    const y = (event.clientY - rect.top) * scaleY;
    context.lineWidth = 2.5;
    context.lineCap = "round";
    context.strokeStyle = "#1a1a1a";
    context.lineTo(x, y);
    context.stroke();
    points.current.push(`${Math.round(x)},${Math.round(y)}`);
  };

  const clear = () => {
    const canvas = canvasRef.current;
    const context = canvas?.getContext("2d");
    if (!canvas || !context) return;
    context.clearRect(0, 0, canvas.width, canvas.height);
    context.beginPath();
    points.current = [];
    emit();
  };

  return (
    <div className="signature-pad">
      <canvas
        ref={canvasRef}
        className="signature-canvas"
        width={640}
        height={180}
        aria-label="Signature"
        onPointerDown={(event) => {
          if (!pointerCaptured(event.pointerType)) return;
          pointer.current = event.pointerType;
          drawing.current = true;
          event.currentTarget.setPointerCapture(event.pointerId);
          const context = canvasRef.current?.getContext("2d");
          const rect = event.currentTarget.getBoundingClientRect();
          const scaleX = event.currentTarget.width / rect.width;
          const scaleY = event.currentTarget.height / rect.height;
          context?.beginPath();
          context?.moveTo((event.clientX - rect.left) * scaleX, (event.clientY - rect.top) * scaleY);
          drawTo(event);
        }}
        onPointerMove={(event) => {
          if (!drawing.current) return;
          drawTo(event);
          if (hasStroke(points.current.join(" "))) emit();
        }}
        onPointerUp={() => {
          drawing.current = false;
          emit();
        }}
        onPointerCancel={() => {
          drawing.current = false;
        }}
      />
      <button type="button" className="btn" onClick={clear}>
        CLEAR
      </button>
    </div>
  );
}
