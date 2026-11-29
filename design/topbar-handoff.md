# Top bar identity and workflow handoff

## Goal

Give AWS App Deployer a recognizable title bar and show the product-specific route from an image in Amazon ECR to an ECS Fargate service and its load-balancer endpoint. The title bar must read like part of a working deployment tool, not a generic template header.

## Layout

- Use a 54-pixel dark navy caption band with a restrained left-to-right navy gradient and a thin blue lower border.
- Show a compact orange container-stack mark, the product name AWS App Deployer, and the subtitle Container delivery.
- Center three compact route chips in order: ECR, ECS Fargate, and ALB. Connect them with thin arrows. Add the short cue Image, service, endpoint.
- Show the current region in a bordered chip on the right. Bind it to the existing region field so it stays current as the user edits the region.
- Reserve the caption-button area and retain the native Windows resize and caption controls.
- Keep the main page heading and operation-status pill as the single source of truth for page and operation state. The title bar route chips are explanatory labels, not status controls.

## Accessibility and layout

- Give the route group a single accessible name that describes the ECR to Fargate to load-balancer flow.
- Give the brand mark a meaningful accessible name. Keep route labels visible so color is never the only cue.
- Do not make any title bar information depend on hover, animation, or color.
- The documented minimum client area is 1040 by 680 logical pixels. Check the title bar at that size and at 100, 125, 150, and 200 percent scaling after the build is available.
- The current top bar has English labels only. Cantonese and bilingual presentation remain incomplete.

## Unverified work

The design-board canvas was unavailable during this task pass. The XAML change is a source implementation, not proof of the built interface. The current ultra-speed feature-or-fix release pass does not include visual captures, so layout and accessibility acceptance remain unverified in the real built application.