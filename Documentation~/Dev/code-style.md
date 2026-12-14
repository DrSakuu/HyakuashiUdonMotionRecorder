# Code style

## Vibes

To write good, maintainable code, consider the following guidelines:

1. **Simplify and Isolate**: Avoid deeply nested code. Break down large functions into ones that each handle a single responsibility. This makes the code easier to understand and maintain. Make as many methods static as possible, and each method should do one thing and one thing only.

2. **Think of the Future**: Write code that is easy for others to work on, not just for you to write. Avoid hypothetical scenarios about future changes and focus on making current code understandable and easy to modify.

3. **Minimize Dependencies**: Ensure that changes in one part of the code do not inadvertently affect others. This helps in maintaining code modularity and prevents unforeseen issues from arising in other parts of the program.

4. **Avoid Assumptions of Perfection**: Acknowledge that no code is perfect. The goal is to write code that makes it easy to find, fix, and test for bugs when they inevitably occur. This helps in dealing with real-world scenarios where requirements and conditions change over time.

5. **Readable Code**: Write code that does not require linear reading from top to bottom to be understood. Effective code should be easily navigable and understandable at a glance. Each line should do one thing only, but make use of the whole width of the line to eliminate redundant lines of code.
